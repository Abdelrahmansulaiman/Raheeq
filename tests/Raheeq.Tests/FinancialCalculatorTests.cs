using Raheeq.Core;

namespace Raheeq.Tests;

public sealed class FinancialCalculatorTests
{
    [Theory]
    [InlineData("عسل زهور", 100, 80)]
    [InlineData("عسل جبلي", 130, 110)]
    public void CustomerPaidDelivery_CalculatesExpectedContribution(string name, decimal price, decimal expected)
    {
        var order = DeliveredOrder(Line(name, 1m, price, 20m));
        order.ActualDeliveryCost = 20m;
        order.DeliveryChargedToCustomer = 20m;

        Assert.Equal(expected, FinancialCalculator.CalculateOrder(order).Contribution);
    }

    [Fact]
    public void WholesaleGift_CalculatesRevenueCostsAndPeriodProfit()
    {
        var order = DeliveredOrder(Line("عسل جملة", 15m, 55m, 20m));
        order.Gifts.Add(new GiftLine { ProductName = "شهد عسل", QuantityKg = 1m, HistoricalCostPerKg = 20m });

        var result = FinancialCalculator.CalculateOrder(order);
        var period = FinancialCalculator.CalculatePeriod([order], 35.68m, 0m);

        Assert.Equal(825m, result.ProductRevenue);
        Assert.Equal(300m, result.ProductCost);
        Assert.Equal(20m, result.GiftCost);
        Assert.Equal(505m, result.Contribution);
        Assert.Equal(469.32m, period.ActualProfit);
    }

    [Fact]
    public void FreeDelivery_IsBusinessExpense()
    {
        var order = DeliveredOrder(Line("عسل جبلي", 1m, 130m, 20m));
        order.ActualDeliveryCost = 20m;
        Assert.Equal(90m, FinancialCalculator.CalculateOrder(order).Contribution);
    }

    [Fact]
    public void MixedDailySales_DeductsAdvertisingOnce()
    {
        var order = DeliveredOrder(Line("عسل جبلي", 1m, 130m, 20m), Line("عسل زهور", 1m, 100m, 20m));
        var result = FinancialCalculator.CalculatePeriod([order], 50m, 0m);
        Assert.Equal(230m, result.DeliveredSales);
        Assert.Equal(140m, result.ActualProfit);
    }

    [Fact]
    public void CancelledOrders_DoNotContributeToPeriodTotals()
    {
        var order = DeliveredOrder(Line("عسل جبلي", 1m, 130m, 20m));
        order.Status = OrderStatus.Cancelled;
        var result = FinancialCalculator.CalculatePeriod([order], 0m, 0m);
        Assert.Equal(0m, result.DeliveredSales);
        Assert.Equal(0m, result.ActualProfit);
    }

    private static Order DeliveredOrder(params OrderLine[] lines)
    {
        var order = new Order { Status = OrderStatus.Delivered };
        order.Lines.AddRange(lines);
        return order;
    }

    private static OrderLine Line(string name, decimal quantity, decimal price, decimal cost) => new()
    {
        ProductName = name,
        QuantityKg = quantity,
        SellingPricePerKg = price,
        HistoricalAcquisitionCostPerKg = cost
    };
}
