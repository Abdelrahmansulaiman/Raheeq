using Raheeq.Core;

namespace Raheeq.Tests;

public sealed class DeliveryPricingTests
{
    [Theory]
    [InlineData(120, 20, 20, 20, 140, 100)]
    [InlineData(120, 20, 20, 0, 120, 80)]
    [InlineData(120, 20, 20, 10, 130, 90)]
    [InlineData(130, 20, 70, 70, 200, 110)]
    public void ProductPriceNeverIncludesDelivery(decimal price, decimal cost, decimal actualDelivery, decimal customerFee, decimal total, decimal profit)
    {
        var order = new Order { ActualDeliveryCost = actualDelivery, DeliveryChargedToCustomer = customerFee };
        order.Lines.Add(new OrderLine { ProductName = "عسل جبلي", QuantityKg = 1, SellingPricePerKg = price, HistoricalAcquisitionCostPerKg = cost });
        var financials = FinancialCalculator.CalculateOrder(order);
        Assert.Equal(price, financials.ProductRevenue);
        Assert.Equal(total, FinancialCalculator.CustomerTotal(order));
        Assert.Equal(profit, financials.Contribution);
    }

    [Fact]
    public void BusinessPaysDeliveryDoesNotChargeCustomer()
    {
        var order = new Order { ActualDeliveryCost = 20, DeliveryChargedToCustomer = 0, DeliveryResponsibility = DeliveryPaymentResponsibility.Business };
        order.Lines.Add(new OrderLine { ProductName = "عسل جبلي", QuantityKg = 1, SellingPricePerKg = 120, HistoricalAcquisitionCostPerKg = 20 });
        Assert.Equal(120m, FinancialCalculator.CustomerTotal(order));
        Assert.Equal(80m, FinancialCalculator.CalculateOrder(order).Contribution);
    }

    [Fact]
    public void UpdatedAcquisitionCostIsSnapshottedOnNewOrder()
    {
        var order = new Order { ActualDeliveryCost = 20, DeliveryChargedToCustomer = 20 };
        order.Lines.Add(new OrderLine { ProductName = "عسل جبلي", QuantityKg = 1, SellingPricePerKg = 130, HistoricalAcquisitionCostPerKg = 24 });
        var result = FinancialCalculator.CalculateOrder(order);
        Assert.Equal(24m, result.ProductCost);
        Assert.Equal(106m, result.Contribution);
    }
}
