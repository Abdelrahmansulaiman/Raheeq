namespace Raheeq.Core;

public sealed record DailyRegisterRow(
    DateOnly Date, int Orders, int Delivered, int Pending, int Returned,
    decimal MountainKg, decimal WildflowerKg, decimal WholesaleKg, decimal GiftKg,
    decimal ProductSales, decimal ProductCosts, decimal GiftCosts, decimal DeliveryExpenses,
    decimal AdvertisingExpenses, decimal OtherExpenses, decimal ExpectedProfit,
    decimal RealizedProfit, decimal CollectedCash, decimal OutstandingPayments);

public static class DailyRegisterCalculator
{
    public static IReadOnlyList<DailyRegisterRow> Build(
        IEnumerable<Order> orders, IEnumerable<Expense> expenses, DateOnly from, DateOnly to)
    {
        var os = orders.Where(x => x.Date >= from && x.Date <= to).ToList();
        var es = expenses.Where(x => x.Date >= from && x.Date <= to && !x.IsDeleted).ToList();
        return Enumerable.Range(0, to.DayNumber - from.DayNumber + 1).Select(i =>
        {
            var date = from.AddDays(i); var day = os.Where(x => x.Date == date).ToList();
            var delivered = day.Where(x => x.Status == OrderStatus.Delivered).ToList();
            var pending = day.Where(x => x.Status is OrderStatus.New or OrderStatus.Preparing or OrderStatus.Dispatched).ToList();
            var returned = day.Where(x => x.Status == OrderStatus.Returned).ToList();
            var all = day.Select(FinancialCalculator.CalculateOrder).ToList();
            var dayExpenses = es.Where(x => x.Date == date).ToList();
            var actual = delivered.Select(FinancialCalculator.CalculateOrder).Sum(x => x.Contribution);
            var expected = pending.Select(FinancialCalculator.CalculateOrder).Sum(x => x.Contribution) - dayExpenses.Sum(x => x.Amount);
            var revenueLines = day.SelectMany(x => x.Lines).ToList();
            return new DailyRegisterRow(date, day.Count, delivered.Count, pending.Count, returned.Count,
                revenueLines.Where(x => x.ProductName == "عسل جبلي").Sum(x => x.QuantityKg),
                revenueLines.Where(x => x.ProductName == "عسل زهور").Sum(x => x.QuantityKg),
                day.Where(x => x.SaleType == SaleType.Wholesale).SelectMany(x => x.Lines).Sum(x => x.QuantityKg),
                day.SelectMany(x => x.Gifts).Sum(x => x.QuantityKg),
                all.Sum(x => x.ProductRevenue), all.Sum(x => x.ProductCost), all.Sum(x => x.GiftCost),
                all.Sum(x => x.NetDeliveryCost), dayExpenses.Where(x => x.Category == "Advertising").Sum(x => x.Amount),
                dayExpenses.Where(x => x.Category != "Advertising").Sum(x => x.Amount), expected,
                actual - dayExpenses.Sum(x => x.Amount), delivered.Sum(x => x.AmountCollected),
                delivered.Where(x => x.PaymentStatus != PaymentStatus.Paid).Sum(x => Math.Max(0, FinancialCalculator.CalculateOrder(x).ProductRevenue - x.AmountCollected)));
        }).ToList();
    }
}
