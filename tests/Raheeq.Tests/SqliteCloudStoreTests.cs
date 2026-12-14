using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Raheeq.Core;
using Raheeq.Infrastructure;

namespace Raheeq.Tests;

public sealed class SqliteCloudStoreTests
{
    [Fact]
    public async Task ExistingOrderAndGiftAreUpdatedWithoutDuplicatingLinesOrRepricingHistory()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<RaheeqDbContext>().UseSqlite(connection).Options;
        await using var db = new RaheeqDbContext(options);
        await db.Database.EnsureCreatedAsync();
        var sync = new SqliteCloudStore(options, Path.GetTempPath());
        var order = new Order { CustomerName = "Synthetic", Discount = 80m,
            Lines = [new() { ProductId = CloudRowCodec.MountainId, ProductName = "جبلي", QuantityKg = 1m, SellingPricePerKg = 130m, HistoricalAcquisitionCostPerKg = 20m },
                     new() { ProductId = CloudRowCodec.WildflowerId, ProductName = "زهور", QuantityKg = .5m, SellingPricePerKg = 100m, HistoricalAcquisitionCostPerKg = 20m }],
            Gifts = [new() { ProductId = CloudRowCodec.MountainId, ProductName = "هدية", QuantityKg = .1m, HistoricalCostPerKg = 20m }] };
        var baseline = CloudRowCodec.Make("order", order.Id, order);
        Assert.True(await sync.ApplyAsync(baseline, null, default));
        order.Status = OrderStatus.Delivered;
        var delivered = CloudRowCodec.Make("order", order.Id, order);
        Assert.True(await sync.ApplyAsync(delivered, baseline, default));
        Assert.False(await sync.ApplyAsync(baseline, baseline, default));
        var actual = await new SqliteBusinessStore(options).GetOrdersAsync();
        var saved = Assert.Single(actual);
        Assert.Equal(OrderStatus.Delivered, saved.Status);
        Assert.Equal(100m, FinancialCalculator.CustomerTotal(saved));
        Assert.Equal(2, saved.Lines.Count);
        Assert.Single(saved.Gifts);
        Assert.All(saved.Lines, x => Assert.Equal(20m, x.HistoricalAcquisitionCostPerKg));
    }

    [Fact]
    public async Task ImportedPurchaseAffectsStockOnceAndRetryCannotRepeatIt()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<RaheeqDbContext>().UseSqlite(connection).Options;
        await using var db = new RaheeqDbContext(options);
        await db.Database.EnsureCreatedAsync();
        var sync = new SqliteCloudStore(options, Path.GetTempPath());
        var purchase = new Purchase { ProductId = CloudRowCodec.MountainId, QuantityKg = 2m, AcquisitionCostPerKg = 25m };
        var row = CloudRowCodec.Make("purchase", purchase.Id, purchase);
        Assert.True(await sync.ApplyAsync(row, null, default));
        Assert.False(await sync.ApplyAsync(row, null, default));
        Assert.Single(await db.InventoryMovements.Where(x => x.PurchaseId == purchase.Id).ToListAsync());
        var product = await db.Products.SingleAsync(x => x.Id == CloudRowCodec.MountainId);
        Assert.Equal(2m, product.InventoryKg);
        Assert.Equal(25m, product.AcquisitionCostPerKg);
    }
}
