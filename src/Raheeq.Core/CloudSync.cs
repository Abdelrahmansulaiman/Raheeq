using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Globalization;

namespace Raheeq.Core;

public sealed record CloudRow(string Key, string Json)
{
    public string Hash => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(Json)));
}
public sealed record CloudRemoteRow(CloudRow Row, string UpdateTime);
public sealed record CloudSyncResult(int Uploaded, int Downloaded, IReadOnlyList<string> Conflicts);
// Only the settings both apps model with the same meaning. Device-only controls remain local.
public sealed record CloudBusinessPreferences(decimal AcquisitionCostPerKg, decimal DailyAdvertisingBudget,
    decimal MountainRetailPrice, decimal MountainWholesalePrice, decimal WildflowerRetailPrice, decimal WildflowerWholesalePrice);

public interface ICloudLocalStore
{
    Task PrepareBackupAsync(CancellationToken ct);
    Task<IReadOnlyList<CloudRow>> ReadAsync(CancellationToken ct);
    Task<bool> ApplyAsync(CloudRow row, CloudRow? expectedLocal, CancellationToken ct);
    Task<Dictionary<string, string>> ReadBaselineAsync(string scope, CancellationToken ct);
    Task SaveBaselineAsync(string scope, IReadOnlyDictionary<string, string> baseline, CancellationToken ct);
}

public interface ICloudRemoteStore
{
    string Scope { get; }
    Task<IReadOnlyList<CloudRemoteRow>> ReadAsync(CancellationToken ct);
    Task<bool> PutAsync(CloudRow row, string? expectedUpdateTime, CancellationToken ct);
}

public enum CloudSyncPolicy { AllRecords, MobileOrderSource, DesktopOrderFollower }

public sealed class CloudSyncEngine(ICloudLocalStore local, CloudSyncPolicy policy = CloudSyncPolicy.AllRecords)
{
    private const string DesktopSourceReady = "!desktop-iphone-source-seen";
    private const string LocalOnly = "!desktop-legacy";
    private bool InScope(string key) => policy == CloudSyncPolicy.AllRecords || key.StartsWith("order-", StringComparison.Ordinal);
    private readonly SemaphoreSlim gate = new(1, 1);
    public async Task<CloudSyncResult> SyncAsync(ICloudRemoteStore remote, CancellationToken ct = default)
    {
        await gate.WaitAsync(ct);
        try
        {
            await local.PrepareBackupAsync(ct);
            var localRows = (await local.ReadAsync(ct)).Where(x => InScope(x.Key)).ToDictionary(x => x.Key);
            var remoteRows = (await remote.ReadAsync(ct)).Where(x => InScope(x.Row.Key)).ToDictionary(x => x.Row.Key);
            var scope = policy == CloudSyncPolicy.AllRecords ? remote.Scope : remote.Scope + "/orders-v1";
            var baseline = await local.ReadBaselineAsync(scope, ct);
            if (policy == CloudSyncPolicy.DesktopOrderFollower && !baseline.ContainsKey(DesktopSourceReady))
            {
                foreach (var key in localRows.Keys) baseline[key] = LocalOnly;
                if (remoteRows.Count > 0) baseline[DesktopSourceReady] = LocalOnly;
                // Persist this before any writes so interruption cannot turn a laptop's older rows into new uploads.
                await local.SaveBaselineAsync(scope, baseline, ct);
            }
            int uploaded = 0, downloaded = 0;
            List<string> conflicts = [];
            foreach (var key in localRows.Keys.Union(remoteRows.Keys).Order(StringComparer.Ordinal))
            {
                ct.ThrowIfCancellationRequested();
                localRows.TryGetValue(key, out var l);
                remoteRows.TryGetValue(key, out var r);
                baseline.TryGetValue(key, out var ancestor);
                var left = l?.Hash;
                var right = r?.Row.Hash;
                if (left == right || ancestor == LocalOnly && r is null) continue;
                if (l is not null && (r is null && ancestor is null || r is not null && ancestor == right))
                {
                    if (await remote.PutAsync(l, r?.UpdateTime, ct)) { baseline[key] = left!; uploaded++; }
                    else conflicts.Add(key);
                }
                else if (r is not null && (l is null || ancestor == left))
                {
                    if (await local.ApplyAsync(r.Row, l, ct)) { baseline[key] = right!; downloaded++; }
                    else conflicts.Add(key);
                }
                else conflicts.Add(key);
            }
            // Establish a common ancestor even on an idempotent retry after an uncertain write.
            foreach (var (key, row) in localRows)
                if (remoteRows.TryGetValue(key, out var remoteRow) && row.Hash == remoteRow.Row.Hash)
                    baseline[key] = row.Hash;
            await local.SaveBaselineAsync(scope, baseline, ct);
            return new(uploaded, downloaded, conflicts);
        }
        finally { gate.Release(); }
    }
}

public static class CloudRowCodec
{
    public static readonly Guid PreferencesId = Guid.Parse("00000000-0000-0000-0000-000000000099");
    public static readonly Guid MountainId = Guid.Parse("00000000-0000-0000-0000-000000000001");
    public static readonly Guid WildflowerId = Guid.Parse("00000000-0000-0000-0000-000000000002");
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        IgnoreReadOnlyProperties = true,
        Converters = { new CanonicalDecimal(), new CanonicalTime() }
    };
    public static CloudRow Make<T>(string kind, Guid id, T model)
    {
        if (model is null) throw new InvalidDataException("Missing local record");
        var element = JsonSerializer.SerializeToElement(model, Json);
        if (model is Order)
        {
            var order = System.Text.Json.Nodes.JsonNode.Parse(element.GetRawText())!.AsObject();
            foreach (var name in new[] { "lines", "gifts" })
            {
                var items = order[name]!.AsArray().Select(node => node!.ToJsonString()).Order(StringComparer.Ordinal).ToArray();
                order[name] = new System.Text.Json.Nodes.JsonArray(items.Select(item => System.Text.Json.Nodes.JsonNode.Parse(item)).ToArray());
            }
            return new($"{kind}-{id:D}", order.ToJsonString(Json));
        }
        return new($"{kind}-{id:D}", element.GetRawText());
    }
    private sealed class CanonicalDecimal : JsonConverter<decimal>
    {
        public override decimal Read(ref Utf8JsonReader reader, Type type, JsonSerializerOptions options) => reader.GetDecimal();
        public override void Write(Utf8JsonWriter writer, decimal value, JsonSerializerOptions options) =>
            writer.WriteRawValue(value.ToString("G29", CultureInfo.InvariantCulture));
    }
    private sealed class CanonicalTime : JsonConverter<DateTimeOffset>
    {
        public override DateTimeOffset Read(ref Utf8JsonReader reader, Type type, JsonSerializerOptions options) => reader.GetDateTimeOffset();
        public override void Write(Utf8JsonWriter writer, DateTimeOffset value, JsonSerializerOptions options) => writer.WriteStringValue(value.ToUniversalTime());
    }
    public static T Read<T>(CloudRow row) => JsonSerializer.Deserialize<T>(row.Json, Json) ?? throw new InvalidDataException("Invalid cloud row");
    public static IEnumerable<CloudRow> Encode(SyncPayload p) => p.Orders.Select(x => Make("order", x.Id, x))
        .Concat(p.Expenses.Select(x => Make("expense", x.Id, x)))
        .Concat(p.Purchases.Select(x => Make("purchase", x.Id, x)));
    public static (string Kind, Guid Id) Parse(string key)
    {
        var split = key.IndexOf('-');
        if (split < 0 || !Guid.TryParseExact(key[(split + 1)..], "D", out var id) || id == Guid.Empty)
            throw new InvalidDataException("Invalid cloud key");
        var kind = key[..split];
        if (kind is not ("order" or "expense" or "purchase" or "preferences") || kind == "preferences" && id != PreferencesId) throw new InvalidDataException("Unsupported cloud record");
        return (kind, id);
    }
}
