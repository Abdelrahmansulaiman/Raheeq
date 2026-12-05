namespace Raheeq.Core;

public sealed record ProfitPlan(decimal Revenue, decimal ProductCost, decimal AdvertisingCost, decimal TotalExpenses, decimal NetProfit);
public static class ProfitPlanCalculator
{
 public static ProfitPlan Calculate(int days, decimal dailyAdvertisingBudget, IEnumerable<(decimal QuantityKg, decimal SellingPrice, decimal Cost)> products, decimal delivery, decimal other)
 {
  var rows=products.ToList();var revenue=rows.Sum(x=>x.QuantityKg*x.SellingPrice);var cost=rows.Sum(x=>x.QuantityKg*x.Cost);var ads=days*dailyAdvertisingBudget;
  return new(revenue,cost,ads,cost+ads+delivery+other,revenue-cost-ads-delivery-other);
 }
 public static decimal RequiredKg(decimal fixedExpenses, decimal targetProfit, decimal sellingPrice, decimal costPerKg)
 {
  var margin=sellingPrice-costPerKg;if(margin<=0)throw new ArgumentOutOfRangeException(nameof(sellingPrice),"Selling price must exceed cost.");
  return Math.Ceiling((fixedExpenses+targetProfit)/margin);
 }
}
