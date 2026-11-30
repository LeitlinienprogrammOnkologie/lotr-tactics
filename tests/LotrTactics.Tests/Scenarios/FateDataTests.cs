using LotrTactics.Core.Placements;
using LotrTactics.Core.Scenarios;

namespace LotrTactics.Tests.Scenarios;

/// <summary>The scenario sets the fate budget and what a placement costs (design §3).</summary>
public class FateDataTests
{
    [Fact]
    public void TheScenarioSetsTheFateBudgetAndTheCostPer10PercentagePoints()
    {
        var scenario = TestScenario.Load(WithFate("""{ "budget": 12, "costPer10Points": 1.5 }"""));

        Assert.Equal(new FateRules(Budget: 12, CostPer10Points: 1.5m), scenario.Fate);
    }

    [Fact]
    public void AScenarioWithoutFateGivesFateNoPoints()
    {
        var scenario = TestScenario.Load(TestScenario.Json("23 September 3018", "30 October 3018"));

        Assert.Equal(0, scenario.Fate.Budget);
    }

    [Theory]
    [InlineData("""{ "budget": -1, "costPer10Points": 1 }""", "fate.budget", "0 or more")]
    [InlineData("""{ "budget": 12, "costPer10Points": 0 }""", "fate.costPer10Points", "more than 0")]
    [InlineData("""{ "budget": 12 }""", "costPer10Points", "")]
    [InlineData("""{ "budget": 12, "costPer10Points": 1, "regenerates": true }""", "regenerates", "")]
    public void WrongFateRulesAreRejected(string fate, string where, string problem)
    {
        var e = Assert.Throws<ScenarioException>(() => TestScenario.Load(WithFate(fate)));

        Assert.Contains(where, e.Message, StringComparison.Ordinal);
        Assert.Contains(problem, e.Message, StringComparison.Ordinal);
    }

    private static string WithFate(string fate) =>
        TestScenario.Json("23 September 3018", "30 October 3018")
            .Replace("\"endConditions\": [", $"\"fate\": {fate},\n  \"endConditions\": [", StringComparison.Ordinal);
}
