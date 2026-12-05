namespace Raheeq.Core;

public static class FinancialCalculator
{
    public static OrderFinancials CalculateOrder(Order order)
    {
        if (order is null) throw new ArgumentNullException(nameof(order));

        var revenue = Math.Max(0m, order.Lines.Sum(x => x.Revenue) - order.Discount);
        var productCost = order.Lines.Sum(x => x.Cost);
        var giftCost = order.Gifts.Sum(x => x.Cost);
        var netDelivery = order.ActualDeliveryCost - order.DeliveryChargedToCustomer;
        var contribution = revenue - productCost - giftCost - netDelivery - order.OtherDirectExpenses;

        return new(revenue, productCost, giftCost, netDelivery, contribution);
    }

    /// <summary>Product price is always separate from delivery. This is the amount the customer pays in total.</summary>
    public static decimal CustomerTotal(Order order) => CalculateOrder(order).ProductRevenue + CustomerDeliveryFee(order);

    public static decimal CustomerDeliveryFee(Order order) => order.DeliveryResponsibility switch
    {
        DeliveryPaymentResponsibility.Business or DeliveryPaymentResponsibility.Pickup => 0m,
        _ => Math.Max(0m, order.DeliveryChargedToCustomer)
    };

    public static PeriodFinancials CalculatePeriod(
        IEnumerable<Order> orders,
        decimal actualAdvertisingSpend,
        decimal otherOperatingExpenses)
    {
        var materialized = orders.ToList();
        var confirmed = materialized.Where(IsConfirmed).ToList();
        var delivered = materialized.Where(x => x.Status == OrderStatus.Delivered).ToList();

        return new(
            confirmed.Sum(x => CalculateOrder(x).ProductRevenue),
            delivered.Sum(x => CalculateOrder(x).ProductRevenue),
            materialized.Sum(x => x.AmountCollected),
            confirmed.Sum(x => CalculateOrder(x).Contribution) - actualAdvertisingSpend - otherOperatingExpenses,
            delivered.Sum(x => CalculateOrder(x).Contribution) - actualAdvertisingSpend - otherOperatingExpenses);
    }

    public static decimal AdvertisingCoverage(decimal realizedContribution, decimal dailyBudget, int days) =>
        dailyBudget <= 0m || days <= 0 ? 0m : realizedContribution / (dailyBudget * days) * 100m;

    private static bool IsConfirmed(Order order) => order.Status is
        OrderStatus.Preparing or OrderStatus.Dispatched or OrderStatus.Delivered;
}
