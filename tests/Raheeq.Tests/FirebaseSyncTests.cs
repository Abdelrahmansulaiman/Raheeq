using System.Net;
using System.Text;
using System.Text.Json;
using Raheeq.Core;

namespace Raheeq.Tests;

public sealed class FirebaseSyncTests
{
    private static readonly string Id = "expense-00000000-0000-0000-0000-000000000001";
    private static CloudRow Row(string value) => new(Id, JsonSerializer.Serialize(new { value }));

    [Fact] public async Task OfflineEditsUploadOnceThenSecondDeviceReceivesAndCanEdit()
    {
        var laptop = new Local(); var mobile = new Local(); var cloud = new Remote();
        var m = new CloudSyncEngine(mobile); var d = new CloudSyncEngine(laptop);
        mobile.Rows[Id] = Row("offline");
        Assert.Equal(1, (await m.SyncAsync(cloud)).Uploaded);
        Assert.Equal(0, (await m.SyncAsync(cloud)).Uploaded);
        Assert.True(mobile.BackupBeforeWrites);
        Assert.Equal(1, (await d.SyncAsync(cloud)).Downloaded);
        laptop.Rows[Id] = Row("edited");
        await d.SyncAsync(cloud);
        Assert.Equal(1, (await m.SyncAsync(cloud)).Downloaded);
        Assert.Equal(Row("edited"), mobile.Rows[Id]);
        Assert.Single(cloud.Rows);
    }

    [Fact] public async Task SimultaneousChangesAndFirstMergeConflictsDoNotOverwriteEitherSide()
    {
        var device = new Local(); var cloud = new Remote(); var engine = new CloudSyncEngine(device);
        device.Rows[Id] = Row("local-first"); cloud.Seed(Row("cloud-first"));
        Assert.Contains(Id, (await engine.SyncAsync(cloud)).Conflicts);
        Assert.Equal(Row("local-first"), device.Rows[Id]);
        cloud.Seed(Row("local-first"));
        await engine.SyncAsync(cloud);
        device.Rows[Id] = Row("local-edit"); cloud.Seed(Row("competing"));
        Assert.Contains(Id, (await engine.SyncAsync(cloud)).Conflicts);
        Assert.Equal(Row("competing"), cloud.Rows[Id].Row);
        Assert.Equal(Row("local-edit"), device.Rows[Id]);
    }

    [Fact] public async Task FailedBackupDoesNotAccessRemoteAndMissingRowsDoNotDeleteLocal()
    {
        var device = new Local { BackupFails = true }; var cloud = new Remote(); var engine = new CloudSyncEngine(device);
        device.Rows[Id] = Row("local");
        await Assert.ThrowsAsync<IOException>(() => engine.SyncAsync(cloud));
        Assert.Equal(0, cloud.Reads);
        device.BackupFails = false;
        await engine.SyncAsync(cloud);
        cloud.Rows.Clear();
        Assert.Contains(Id, (await engine.SyncAsync(cloud)).Conflicts);
        Assert.Equal(Row("local"), device.Rows[Id]);
    }

    [Fact] public async Task LocalWriteRaceDoesNotOverwriteTheNewLocalRecord()
    {
        var local = new Local(); var cloud = new Remote(); var engine = new CloudSyncEngine(local);
        cloud.Seed(Row("remote"));
        local.BeforeApply = () => local.Rows[Id] = Row("typed-while-syncing");
        Assert.Contains(Id, (await engine.SyncAsync(cloud)).Conflicts);
        Assert.Equal(Row("typed-while-syncing"), local.Rows[Id]);
    }

    [Fact] public async Task LostAcknowledgementDoesNotDuplicateOrderAndEstablishesBaseline()
    {
        var device = new Local(); var cloud = new Remote { LoseNextAck = true }; var engine = new CloudSyncEngine(device);
        device.Rows[Id] = Row("local");
        await Assert.ThrowsAsync<IOException>(() => engine.SyncAsync(cloud));
        Assert.Single(cloud.Rows);
        Assert.Equal(0, (await engine.SyncAsync(cloud)).Uploaded);
        device.Rows[Id] = Row("edit");
        Assert.Equal(1, (await engine.SyncAsync(cloud)).Uploaded);
        Assert.Single(cloud.Rows);
    }

    [Fact] public async Task PhoneSeedsOrdersOnlyAndDesktopNeverUploadsItsOldLedger()
    {
        var legacy = "order-" + Guid.NewGuid().ToString("D");
        var early = "order-" + Guid.NewGuid().ToString("D");
        var phoneId = "order-" + Guid.NewGuid().ToString("D");
        var newDesktop = "order-" + Guid.NewGuid().ToString("D");
        var laptop = new Local(); var phone = new Local(); var cloud = new Remote();
        var d = new CloudSyncEngine(laptop, CloudSyncPolicy.DesktopOrderFollower);
        var m = new CloudSyncEngine(phone, CloudSyncPolicy.MobileOrderSource);
        laptop.Rows[legacy] = new(legacy, "{}");
        Assert.Equal(0, (await d.SyncAsync(cloud)).Uploaded);
        laptop.Rows[early] = new(early, "{}");
        phone.Rows[Id] = Row("expense");
        phone.Rows[phoneId] = new(phoneId, "{}");
        Assert.Equal(1, (await m.SyncAsync(cloud)).Uploaded);
        Assert.Equal(1, (await d.SyncAsync(cloud)).Downloaded);
        laptop.Rows[legacy] = new(legacy, "{\"edit\":true}");
        laptop.Rows[newDesktop] = new(newDesktop, "{}");
        Assert.Equal(1, (await d.SyncAsync(cloud)).Uploaded);
        Assert.Equal(1, (await m.SyncAsync(cloud)).Downloaded);
        Assert.Equal(2, cloud.Rows.Count);
        Assert.Contains(legacy, laptop.Rows.Keys);
        Assert.DoesNotContain(legacy, cloud.Rows.Keys);
        Assert.DoesNotContain(early, cloud.Rows.Keys);
        Assert.DoesNotContain(Id, cloud.Rows.Keys);
    }

    [Fact] public void StableOrderHashIgnoresStorageScaleTimeOffsetAndLineOrdering()
    {
        var first = new OrderLine { ProductName = "a", QuantityKg = 1.000m };
        var second = new OrderLine { ProductName = "b", SellingPricePerKg = 20.00m };
        var id = Guid.NewGuid();
        var time = DateTimeOffset.Parse("2026-12-14T22:00:00+02:00");
        var a = new Order { Id = id, OrderNumber = "test", CreatedAt = time, Discount = 80.0m, Lines = [first, second] };
        var b = new Order { Id = id, OrderNumber = "test", CreatedAt = time.ToUniversalTime(), Discount = 80m, Lines = [second, first] };
        Assert.Equal(CloudRowCodec.Make("order", id, a).Hash, CloudRowCodec.Make("order", id, b).Hash);
    }

    [Fact] public async Task FirebaseTransportUsesOwnerTokenServerTimestampAndWritePrecondition()
    {
        string stamp = "2026-12-14T20:00:00.123Z";
        var handler = new MockHttp(req =>
        {
            if (req.RequestUri!.Host == "identitytoolkit.googleapis.com") return Reply("""{"localId":"owner","idToken":"id-token","refreshToken":"refresh-token","expiresIn":"3600"}""");
            Assert.Equal("id-token", req.Headers.Authorization?.Parameter);
            if (req.RequestUri.AbsolutePath.EndsWith(":runQuery")) return Reply($$"""[{"readTime":"{{stamp}}"}]""");
            Assert.EndsWith(":commit", req.RequestUri.AbsolutePath);
            using var doc = JsonDocument.Parse(req.Content!.ReadAsStringAsync().GetAwaiter().GetResult());
            var write = doc.RootElement.GetProperty("writes")[0];
            Assert.False(write.GetProperty("currentDocument").GetProperty("exists").GetBoolean());
            Assert.Contains("/owners/owner/raheeqRows/", write.GetProperty("update").GetProperty("name").GetString());
            Assert.Equal("REQUEST_TIME", write.GetProperty("updateTransforms")[0].GetProperty("setToServerValue").GetString());
            return Reply($$"""{"writeResults":[{"updateTime":"{{stamp}}"}]}""");
        });
        using HttpClient http = new(handler);
        var firebase = await FirebaseSparkStore.SignInAsync(http, new("raheeq-test", new string('a', 24)), "test@example.com", "fake-only");
        Assert.Empty(await firebase.ReadAsync(default));
        Assert.True(await firebase.PutAsync(Row("one"), null, default));
        Assert.Single(await firebase.ReadAsync(default));
    }
    [Fact] public async Task InvalidLoginPreservesProviderCodeWithoutExposingTheSubmittedPassword()
    {
        var handler = new MockHttp(req =>
        {
            using var request = JsonDocument.Parse(req.Content!.ReadAsStringAsync().GetAwaiter().GetResult());
            Assert.Equal("test@example.invalid", request.RootElement.GetProperty("email").GetString());
            Assert.True(request.RootElement.GetProperty("returnSecureToken").GetBoolean());
            return new HttpResponseMessage(HttpStatusCode.BadRequest)
            { Content = new StringContent("""{"error":{"message":"INVALID_LOGIN_CREDENTIALS"}}""", Encoding.UTF8, "application/json") };
        });
        using HttpClient http = new(handler);
        var e = await Assert.ThrowsAsync<FirebaseRequestException>(() => FirebaseSparkStore.SignInAsync(http, new("raheeq-test", new string('a', 24)), "test@example.invalid", "fake-only"));
        Assert.Equal("INVALID_LOGIN_CREDENTIALS", e.Code);
        Assert.DoesNotContain("fake-only", e.Message);
    }

    private static HttpResponseMessage Reply(string json) => new(HttpStatusCode.OK) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
    private sealed class MockHttp(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct) => Task.FromResult(respond(request));
    }
    private sealed class Local : ICloudLocalStore
    {
        public Dictionary<string, CloudRow> Rows = [];
        private Dictionary<string, string> state = [];
        public bool BackupBeforeWrites, BackupFails;
        public Action? BeforeApply;
        public Task PrepareBackupAsync(CancellationToken ct) { if (BackupFails) throw new IOException(); BackupBeforeWrites = true; return Task.CompletedTask; }
        public Task<IReadOnlyList<CloudRow>> ReadAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<CloudRow>>(Rows.Values.ToArray());
        public Task<bool> ApplyAsync(CloudRow row, CloudRow? expected, CancellationToken ct) { BeforeApply?.Invoke(); if (Rows.GetValueOrDefault(row.Key) != expected) return Task.FromResult(false); Rows[row.Key] = row; return Task.FromResult(true); }
        public Task<Dictionary<string, string>> ReadBaselineAsync(string scope, CancellationToken ct) => Task.FromResult(new Dictionary<string, string>(state));
        public Task SaveBaselineAsync(string scope, IReadOnlyDictionary<string, string> baseline, CancellationToken ct) { state = new(baseline); return Task.CompletedTask; }
    }
    private sealed class Remote : ICloudRemoteStore
    {
        public readonly Dictionary<string, CloudRemoteRow> Rows = [];
        public bool LoseNextAck;
        public int Reads;
        public string Scope => "test";
        public void Seed(CloudRow row) => Rows[row.Key] = new(row, Guid.NewGuid().ToString());
        public Task<IReadOnlyList<CloudRemoteRow>> ReadAsync(CancellationToken ct) { Reads++; return Task.FromResult<IReadOnlyList<CloudRemoteRow>>(Rows.Values.ToArray()); }
        public Task<bool> PutAsync(CloudRow row, string? tag, CancellationToken ct) { if (Rows.GetValueOrDefault(row.Key)?.UpdateTime != tag) return Task.FromResult(false); Seed(row); if (LoseNextAck) { LoseNextAck = false; throw new IOException(); } return Task.FromResult(true); }
    }
}
