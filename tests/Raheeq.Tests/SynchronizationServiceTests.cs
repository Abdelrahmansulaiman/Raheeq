using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Raheeq.Core;
using Raheeq.Infrastructure;

namespace Raheeq.Tests;

public sealed class SynchronizationServiceTests
{
    [Fact]
    public async Task LegacyMobileRecordsAreImportedIdempotentlyAndPulled()
    {
        await using var fixture = await SyncFixture.CreateAsync();
        var order = NewOrder();
        var payload = new SyncPayload([order], [], [], [], null);
        var first = await fixture.Service.PushAsync(payload);
        var repeated = await fixture.Service.PushAsync(payload);
        Assert.Contains(order.Id, first.Acknowledged);
        Assert.Contains(order.Id, repeated.Acknowledged);
        Assert.Single((await fixture.Service.PullAsync()).Payload.Orders);
    }

    [Fact]
    public async Task SameVersionDifferentFinancialRecordIsAConflict()
    {
        await using var fixture = await SyncFixture.CreateAsync();
        var order = NewOrder();
        await fixture.Service.PushAsync(new([order], [], [], [], null));
        var changed = NewOrder(order.Id, "Different customer", order.Version);
        var result = await fixture.Service.PushAsync(new([changed], [], [], [], null));
        Assert.Contains(order.Id, result.Conflicts);
        Assert.Equal(order.CustomerName, Assert.Single((await fixture.Service.PullAsync()).Payload.Orders).CustomerName);
    }

    [Fact]
    public async Task NewerSettingsPropagateWithoutChangingHistoricalOrderCost()
    {
        await using var fixture = await SyncFixture.CreateAsync();
        var order = NewOrder();
        await fixture.Service.PushAsync(new([order], [], [], [], null));
        var settings = new BusinessSettings { DefaultAcquisitionCost = 24m, Version = 2, UpdatedAt = DateTimeOffset.UtcNow };
        await fixture.Service.PushAsync(new([], [], [], [], settings));
        var pulled = await fixture.Service.PullAsync();
        Assert.Equal(24m, pulled.Payload.Settings!.DefaultAcquisitionCost);
        Assert.Equal(20m, Assert.Single(Assert.Single(pulled.Payload.Orders).Lines).HistoricalAcquisitionCostPerKg);
    }

    [Fact]
    public async Task ExistingDesktopAndLegacyMobileOrdersAreBothPreserved()
    {
        await using var fixture = await SyncFixture.CreateAsync();
        var desktop = NewOrder(customer: "Desktop");
        var mobile = NewOrder(customer: "Mobile");
        await fixture.Service.PushAsync(new([desktop], [], [], [], null));
        await fixture.Service.PushAsync(new([mobile], [], [], [], null));
        var rows = (await fixture.Service.PullAsync()).Payload.Orders;
        Assert.Equal(2, rows.Count);
        Assert.Contains(rows, x => x.Id == desktop.Id);
        Assert.Contains(rows, x => x.Id == mobile.Id);
    }

    [Fact]
    public async Task TenRetriesNeverDuplicateAnOrder()
    {
        await using var fixture = await SyncFixture.CreateAsync();
        var order = NewOrder(); var payload = new SyncPayload([order], [], [], [], null);
        for (var i = 0; i < 10; i++) Assert.Contains(order.Id, (await fixture.Service.PushAsync(payload)).Acknowledged);
        Assert.Single((await fixture.Service.PullAsync()).Payload.Orders);
    }

    [Fact]
    public async Task EmptyIncomingPayloadNeverDeletesExistingRecords()
    {
        await using var fixture = await SyncFixture.CreateAsync();
        var order = NewOrder(); await fixture.Service.PushAsync(new([order], [], [], [], null));
        await fixture.Service.PushAsync(new([], [], [], [], null));
        Assert.Equal(order.Id, Assert.Single((await fixture.Service.PullAsync()).Payload.Orders).Id);
    }

    private static Order NewOrder(Guid? id = null, string customer = "Legacy mobile", long version = 1)
    {
        var order = new Order { CustomerName = customer, Version = version };
        if (id is not null) typeof(Order).GetProperty(nameof(Order.Id))!.SetValue(order, id.Value);
        order.Lines.Add(new OrderLine { ProductId = Guid.NewGuid(), ProductName = "عسل", QuantityKg = 1, SellingPricePerKg = 100, HistoricalAcquisitionCostPerKg = 20 });
        return order;
    }

    private sealed class SyncFixture(SqliteConnection connection, SynchronizationService service) : IAsyncDisposable
    {
        public SynchronizationService Service { get; } = service;
        public static async Task<SyncFixture> CreateAsync()
        {
            var connection = new SqliteConnection("Data Source=:memory:"); await connection.OpenAsync();
            var options = new DbContextOptionsBuilder<RaheeqDbContext>().UseSqlite(connection).Options;
            await using var db = new RaheeqDbContext(options); await db.Database.EnsureCreatedAsync();
            return new(connection, new SynchronizationService(options));
        }
        public ValueTask DisposeAsync() => connection.DisposeAsync();
    }
}
