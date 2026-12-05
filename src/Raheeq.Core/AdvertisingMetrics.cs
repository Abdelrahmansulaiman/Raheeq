namespace Raheeq.Core;

public sealed record AdvertisingPerformance(decimal? CostPerConversation, decimal? CostPerOrder, decimal? ConversionRate, decimal? Roas, decimal AdvertisingProfit);
public static class AdvertisingCalculator
{
 public static AdvertisingPerformance Calculate(decimal spend, decimal conversations, int orders, decimal revenue, decimal contribution) => new(
  conversations > 0 ? spend / conversations : null,
  orders > 0 ? spend / orders : null,
  conversations > 0 ? orders / conversations * 100m : null,
  spend > 0 ? revenue / spend : null,
  contribution - spend);
}
