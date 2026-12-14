using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Raheeq.Core;

public sealed record FirebaseSetup(string ProjectId, string WebApiKey);
public sealed record FirebaseSession(string UserId, string RefreshToken);

// Firebase REST deliberately uses a scoped Auth ID token, never a service account or admin key.
public sealed class FirebaseSparkStore : ICloudRemoteStore
{
    private readonly HttpClient http;
    private readonly FirebaseSetup setup;
    private string idToken = "";
    private DateTimeOffset expiry;
    private DateTimeOffset fullRefresh;
    private DateTimeOffset lastReadTime;
    private readonly Dictionary<string, CloudRemoteRow> snapshot = [];
    public FirebaseSession Session { get; private set; }
    public string Scope => $"firebase:{setup.ProjectId}:{Session.UserId}";
    private string database => $"projects/{setup.ProjectId}/databases/(default)/documents";
    private static string firestore => "https://firestore.googleapis.com/v1/";
    private string ownerPath => $"owners/{Uri.EscapeDataString(Session.UserId)}";

    private FirebaseSparkStore(HttpClient http, FirebaseSetup setup, FirebaseSession session)
    {
        if (!Regex.IsMatch(setup.ProjectId, "^[a-z][a-z0-9-]{4,28}[a-z0-9]$") ||
            !Regex.IsMatch(setup.WebApiKey, "^[A-Za-z0-9_-]{20,100}$")) throw new ArgumentException("إعداد Firebase غير صالح.");
        if (string.IsNullOrWhiteSpace(session.UserId)) throw new ArgumentException("حساب Firebase غير صالح.");
        this.http = http;
        this.setup = setup;
        Session = session;
    }
    public static FirebaseSparkStore Resume(HttpClient http, FirebaseSetup setup, FirebaseSession session) => new(http, setup, session);
    public static async Task<FirebaseSparkStore> SignInAsync(HttpClient http, FirebaseSetup setup, string email, string password, CancellationToken ct = default)
    {
        var store = new FirebaseSparkStore(http, setup, new FirebaseSession("pending", ""));
        using var response = await http.PostAsJsonAsync($"https://identitytoolkit.googleapis.com/v1/accounts:signInWithPassword?key={setup.WebApiKey}", new { email, password, returnSecureToken = true }, ct);
        using var doc = await Decode(response, ct);
        store.LoadToken(doc.RootElement, "localId", "idToken", "refreshToken", "expiresIn");
        return store;
    }
    private void LoadToken(JsonElement root, string userKey, string tokenKey, string refreshKey, string expiryKey)
    {
        var user = Required(root, userKey);
        if (Session.UserId != "pending" && Session.UserId != user) throw new InvalidDataException("تغيّر حساب Firebase.");
        Session = new(user, Required(root, refreshKey));
        idToken = Required(root, tokenKey);
        expiry = DateTimeOffset.UtcNow.AddSeconds(int.Parse(Required(root, expiryKey), System.Globalization.CultureInfo.InvariantCulture));
    }
    private async Task<HttpResponseMessage> SendAsync(HttpMethod method, string url, HttpContent? content, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(method, url) { Content = content };
        if (expiry < DateTimeOffset.UtcNow.AddMinutes(2))
        {
            using var form = new FormUrlEncodedContent(new Dictionary<string, string> { ["grant_type"] = "refresh_token", ["refresh_token"] = Session.RefreshToken });
            using var response = await http.PostAsync($"https://securetoken.googleapis.com/v1/token?key={setup.WebApiKey}", form, ct);
            using var token = await Decode(response, ct);
            LoadToken(token.RootElement, "user_id", "id_token", "refresh_token", "expires_in");
        }
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", idToken);
        return await http.SendAsync(request, ct);
    }
    public async Task<IReadOnlyList<CloudRemoteRow>> ReadAsync(CancellationToken ct)
    {
        var full = lastReadTime == default || DateTimeOffset.UtcNow - fullRefresh > TimeSpan.FromHours(6);
        var query = new Dictionary<string, object> { ["from"] = new[] { new { collectionId = "raheeqRows" } } };
        if (!full)
        {
            // Include overlap at the boundary for late server transforms; refresh all periodically.
            query["where"] = new { fieldFilter = new { field = new { fieldPath = "modifiedAt" }, op = "GREATER_THAN_OR_EQUAL", value = new { timestampValue = lastReadTime.AddMinutes(-2).UtcDateTime.ToString("O") } } };
        }
        using var response = await SendAsync(HttpMethod.Post, $"{firestore}{database}/{ownerPath}:runQuery", JsonContent.Create(new { structuredQuery = query }), ct);
        using var page = await Decode(response, ct);
        Dictionary<string, CloudRemoteRow> read = [];
        DateTimeOffset readTime = default;
        foreach (var result in page.RootElement.EnumerateArray())
        {
            if (result.TryGetProperty("readTime", out var time))
            {
                var parsed = time.GetDateTimeOffset();
                if (parsed > readTime) readTime = parsed;
            }
            if (!result.TryGetProperty("document", out var item)) continue;
            var key = Required(item, "name").Split('/')[^1];
            CloudRowCodec.Parse(key);
            read.Add(key, new(new(key, Required(item.GetProperty("fields").GetProperty("json"), "stringValue")), Required(item, "updateTime")));
        }
        if (readTime == default) throw new InvalidDataException("Firebase did not confirm the read time.");
        if (full) { snapshot.Clear(); fullRefresh = DateTimeOffset.UtcNow; }
        foreach (var (key, row) in read) snapshot[key] = row;
        lastReadTime = readTime;
        return snapshot.Values.ToArray();
    }
    public async Task<bool> PutAsync(CloudRow row, string? expectedUpdateTime, CancellationToken ct)
    {
        CloudRowCodec.Parse(row.Key);
        if (Encoding.UTF8.GetByteCount(row.Json) > 750000) throw new InvalidDataException("حجم السجل أكبر من حد المزامنة.");
        object condition = expectedUpdateTime is null ? new { exists = false } : new { updateTime = expectedUpdateTime };
        using var body = JsonContent.Create(new { writes = new[] { new {
            update = new { name = $"{database}/{ownerPath}/raheeqRows/{row.Key}", fields = new { json = new { stringValue = row.Json } } },
            updateTransforms = new[] { new { fieldPath = "modifiedAt", setToServerValue = "REQUEST_TIME" } }, currentDocument = condition
        } } });
        using var res = await SendAsync(HttpMethod.Post, $"{firestore}{database}:commit", body, ct);
        if (res.StatusCode is HttpStatusCode.Conflict or HttpStatusCode.PreconditionFailed or HttpStatusCode.NotFound) return false;
        if (res.StatusCode == HttpStatusCode.BadRequest)
        {
            using var doc = await JsonDocument.ParseAsync(await res.Content.ReadAsStreamAsync(ct), cancellationToken: ct);
            if (doc.RootElement.TryGetProperty("error", out var err) && err.TryGetProperty("status", out var status) && status.GetString() is "FAILED_PRECONDITION" or "ALREADY_EXISTS") return false;
        }
        using var receipt = await Decode(res, ct);
        snapshot[row.Key] = new(row, Required(receipt.RootElement.GetProperty("writeResults")[0], "updateTime"));
        return true;
    }
    private static string Required(JsonElement element, string key) => element.GetProperty(key).GetString() ?? throw new InvalidDataException("استجابة Firebase ناقصة.");
    private static async Task<JsonDocument> Decode(HttpResponseMessage response, CancellationToken ct)
    {
        response.EnsureSuccessStatusCode();
        return await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(ct), cancellationToken: ct);
    }
}
