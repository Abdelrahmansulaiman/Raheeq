using Raheeq.Core;
namespace Raheeq.Tests;
public sealed class ProfitPlanTests
{
 [Theory][InlineData(55,43)][InlineData(100,19)][InlineData(130,14)] public void MonthlyBreakEvenMatchesExamples(decimal price,decimal kg)=>Assert.Equal(kg,ProfitPlanCalculator.RequiredKg(1500m,0m,price,20m));
}
