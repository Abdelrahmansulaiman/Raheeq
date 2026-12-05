using Raheeq.Core;
namespace Raheeq.Tests;
public sealed class AdvertisingCalculatorTests
{
 [Fact] public void ExampleMetricsAreCorrect(){var r=AdvertisingCalculator.Calculate(35.68m,8m,2,825m,505m);Assert.Equal(4.46m,r.CostPerConversation);Assert.Equal(17.84m,r.CostPerOrder);Assert.Equal(25m,r.ConversionRate);Assert.Equal(469.32m,r.AdvertisingProfit);}
 [Fact] public void ZeroDenominatorsAreUnavailable(){var r=AdvertisingCalculator.Calculate(0,0,0,0,0);Assert.Null(r.CostPerConversation);Assert.Null(r.CostPerOrder);Assert.Null(r.ConversionRate);Assert.Null(r.Roas);}
}
