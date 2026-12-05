using Raheeq.Core;

namespace Raheeq.Tests;

public sealed class DailyRegisterTests
{
    [Fact]
    public void PendingAcceptanceDatasetProducesExpectedProjectedContribution()
    {
        var date = new DateOnly(2026, 12, 4);
        var one = new Order { Date = date, ActualDeliveryCost = 70m, DeliveryChargedToCustomer = 70m };
        one.Lines.Add(new OrderLine { ProductName = "عسل جبلي", QuantityKg = 2, SellingPricePerKg = 130, HistoricalAcquisitionCostPerKg = 20 });
        one.Lines.Add(new OrderLine { ProductName = "عسل زهور", QuantityKg = 1, SellingPricePerKg = 100, HistoricalAcquisitionCostPerKg = 20 });
        one.Discount = 80m;
        var two = new Order { Date = date, SaleType = SaleType.Wholesale };
        two.Lines.Add(new OrderLine { ProductName = "عسل جملة", QuantityKg = 15, SellingPricePerKg = 55, HistoricalAcquisitionCostPerKg = 20 });
        two.Gifts.Add(new GiftLine { ProductName = "شهد عسل", QuantityKg = 1, HistoricalCostPerKg = 20 });
        var three = new Order { Date = date, ActualDeliveryCost = 20m, DeliveryChargedToCustomer = 20m };
        three.Lines.Add(new OrderLine { ProductName = "عسل جبلي", QuantityKg = 1.5m, SellingPricePerKg = 80, HistoricalAcquisitionCostPerKg = 20 });
        three.Discount = 10m;

        var rows = DailyRegisterCalculator.Build([one, two, three], [new Expense { Date = date, Category = "Advertising", Amount = 50m }], date, date);

        var row = Assert.Single(rows);
        Assert.Equal(3, row.Orders);
        Assert.Equal(19.5m, row.MountainKg + row.WildflowerKg + row.WholesaleKg);
        Assert.Equal(1m, row.GiftKg);
        Assert.Equal(755m, row.ExpectedProfit);
    }

    [Fact]
    public void DeliveredUnpaidIsOutstandingButCancelledIsNotRealized()
    {
        var date = DateOnly.FromDateTime(DateTime.Today);
        var delivered = new Order { Date = date, Status = OrderStatus.Delivered, PaymentStatus = PaymentStatus.Unpaid };
        delivered.Lines.Add(new OrderLine { ProductName = "عسل جبلي", QuantityKg = 1, SellingPricePerKg = 130, HistoricalAcquisitionCostPerKg = 20 });
        var cancelled = new Order { Date = date, Status = OrderStatus.Cancelled };
        cancelled.Lines.Add(new OrderLine { ProductName = "عسل جبلي", QuantityKg = 1, SellingPricePerKg = 130, HistoricalAcquisitionCostPerKg = 20 });
        var row = Assert.Single(DailyRegisterCalculator.Build([delivered, cancelled], [], date, date));
        Assert.Equal(110m, row.RealizedProfit);
        Assert.Equal(130m, row.OutstandingPayments);
    }
}
