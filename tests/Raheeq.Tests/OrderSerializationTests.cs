using System.Text.Json;
using Raheeq.Core;

namespace Raheeq.Tests;

public sealed class OrderSerializationTests
{
    [Fact]
    public void IndexedDbRoundTripPreservesLinesAndAmounts()
    {
        var original = new Order();
        original.Lines.Add(new OrderLine { ProductName = "عسل جبلي", QuantityKg = 1.5m, SellingPricePerKg = 130m, HistoricalAcquisitionCostPerKg = 20m });
        var restored = JsonSerializer.Deserialize<Order>(JsonSerializer.Serialize(original))!;
        Assert.Single(restored.Lines);
        Assert.Equal(195m, FinancialCalculator.CalculateOrder(restored).ProductRevenue);
        Assert.Equal(165m, FinancialCalculator.CalculateOrder(restored).Contribution);
    }
}
