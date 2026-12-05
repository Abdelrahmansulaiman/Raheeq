using Microsoft.EntityFrameworkCore;
using Microsoft.Data.Sqlite;
using Raheeq.Core;
using Raheeq.Infrastructure;

namespace Raheeq.Tests;

public sealed class SqliteBusinessStoreTests
{
    [Fact]
    public async Task OrderPersistsWithLinesAndHistoricalAmounts()
    {
        var path = Path.Combine(Path.GetTempPath(), $"raheeq-test-{Guid.NewGuid():N}.db");
        var options = new DbContextOptionsBuilder<RaheeqDbContext>().UseSqlite($"Data Source={path}").Options;
        try
        {
            await using (var db = new RaheeqDbContext(options)) await db.Database.EnsureCreatedAsync();
            var store = new SqliteBusinessStore(options);
            var order = new Order { CustomerName = "اختبار" };
            order.Lines.Add(new OrderLine { ProductName = "عسل جبلي", QuantityKg = 2m, SellingPricePerKg = 130m, HistoricalAcquisitionCostPerKg = 20m });
            await store.AddOrderAsync(order);
            var restored = Assert.Single(await store.GetOrdersAsync());
            Assert.Single(restored.Lines);
            Assert.Equal(260m, FinancialCalculator.CalculateOrder(restored).ProductRevenue);
            Assert.Equal(220m, FinancialCalculator.CalculateOrder(restored).Contribution);
        }
        finally { SqliteConnection.ClearAllPools(); if (File.Exists(path)) File.Delete(path); }
    }
}
