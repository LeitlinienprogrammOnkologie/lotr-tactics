using LotrTactics.Core.Placements;
using LotrTactics.Core.Scenarios;

namespace LotrTactics.Tests.Scenarios;

/// <summary>
/// The scenario sets the fate budget and what its points do (design §3), which are one of two prices (ADR-0010), and the odds
/// price asks more of the anchors.
/// </summary>
public class FateDataTests
{
    private const string Odds =
        """{ "budget": 12, "odds": { "perPoint": 2, "limit": 4, "early": { "days": 30, "factor": 1.5 }, "withdrawal": { "returns": 0.5 } } }""";

    [Fact]
    public void TheScenarioSetsTheFateBudgetAndTheCostPer10PercentagePoints()
    {
        var scenario = TestScenario.Load(WithFate("""{ "budget": 12, "costPer10Points": 1.5 }"""));

        Assert.Equal(new FateRules(Budget: 12, new PercentagePrice(CostPer10Points: 1.5m)), scenario.Fate);
    }

    [Fact]
    public void TheScenarioCanPriceItsPointsByTheOddsInstead()
    {
        var scenario = TestScenario.Load(WithFate(
            """{ "budget": 12, "odds": { "perPoint": 2, "limit": 4, "early": { "days": 30, "factor": 1.5 }, "withdrawal": { "returns": 0.25 } } }"""));

        Assert.Equal(
            new FateRules(Budget: 12, new OddsPrice(PerPoint: 2, Limit: 4, EarlyDays: 30, EarlyFactor: 1.5, WithdrawalReturns: 0.25m)),
            scenario.Fate);
    }

    /// <summary>A withdrawal after the day may return none of the points it takes back, or all of them, and so lose none.</summary>
    [Theory]
    [InlineData("0", 0)]
    [InlineData("1", 1)]
    [InlineData("0.75", 0.75)]
    public void AWithdrawalCanReturnAnyShareFromNoneToAll(string returns, decimal share)
    {
        var scenario = TestScenario.Load(WithFate(Odds.Replace("\"returns\": 0.5", $"\"returns\": {returns}", StringComparison.Ordinal)));

        Assert.Equal(share, Assert.IsType<OddsPrice>(scenario.Fate.Price).WithdrawalReturns);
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
    [InlineData("""{ "budget": 12 }""", "fate", "either \"costPer10Points\" or \"odds\"")]
    [InlineData("""{ "budget": 12, "costPer10Points": 1, "odds": { "perPoint": 2, "limit": 4, "early": { "days": 30, "factor": 1.5 }, "withdrawal": { "returns": 0.5 } } }""", "fate", "not both")]
    [InlineData("""{ "budget": 12.5, "odds": { "perPoint": 2, "limit": 4, "early": { "days": 30, "factor": 1.5 }, "withdrawal": { "returns": 0.5 } } }""", "fate.budget", "whole number")]
    [InlineData("""{ "budget": 12, "odds": { "perPoint": 1, "limit": 4, "early": { "days": 30, "factor": 1.5 }, "withdrawal": { "returns": 0.5 } } }""", "fate.odds.perPoint", "more than 1")]
    [InlineData("""{ "budget": 12, "odds": { "perPoint": 1e999, "limit": 4, "early": { "days": 30, "factor": 1.5 }, "withdrawal": { "returns": 0.5 } } }""", "fate.odds.perPoint", "more than 1")]
    [InlineData("""{ "budget": 12, "odds": { "perPoint": 2, "limit": 0, "early": { "days": 30, "factor": 1.5 }, "withdrawal": { "returns": 0.5 } } }""", "fate.odds.limit", "1 or more")]
    [InlineData("""{ "budget": 12, "odds": { "perPoint": 2, "limit": 4, "early": { "days": 0, "factor": 1.5 }, "withdrawal": { "returns": 0.5 } } }""", "fate.odds.early.days", "1 or more")]
    [InlineData("""{ "budget": 12, "odds": { "perPoint": 2, "limit": 4, "early": { "days": 30, "factor": 0.5 }, "withdrawal": { "returns": 0.5 } } }""", "fate.odds.early.factor", "1 or more")]
    [InlineData("""{ "budget": 12, "odds": { "perPoint": 2, "limit": 4, "early": { "days": 30, "factor": 1e999 }, "withdrawal": { "returns": 0.5 } } }""", "fate.odds.early.factor", "1 or more")]
    [InlineData("""{ "budget": 12, "odds": { "perPoint": 2, "limit": 4, "early": { "days": 30, "factor": 1.5 }, "withdrawal": { "returns": -0.1 } } }""", "fate.odds.withdrawal.returns", "from 0 to 1, but is -0.1")]
    [InlineData("""{ "budget": 12, "odds": { "perPoint": 2, "limit": 4, "early": { "days": 30, "factor": 1.5 }, "withdrawal": { "returns": 1.01 } } }""", "fate.odds.withdrawal.returns", "from 0 to 1, but is 1.01")]
    [InlineData("""{ "budget": 12, "odds": { "perPoint": 2, "limit": 4, "early": { "days": 30, "factor": 1.5 }, "withdrawal": { } } }""", "'returns'", "missing required properties")]
    [InlineData("""{ "budget": 12, "odds": { "perPoint": 2, "limit": 4, "early": { "days": 30, "factor": 1.5 } } }""", "'withdrawal'", "missing required properties")]
    [InlineData("""{ "budget": 12, "odds": { "perPoint": 2, "limit": 4 } }""", "'early'", "missing required properties")]
    [InlineData("""{ "budget": 12, "costPer10Points": 1, "regenerates": true }""", "'regenerates'", "could not be mapped")]
    public void WrongFateRulesAreRejected(string fate, string where, string problem)
    {
        var e = Assert.Throws<ScenarioException>(() => TestScenario.Load(WithFate(fate)));

        Assert.Contains(where, e.Message, StringComparison.Ordinal);
        Assert.Contains(problem, e.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("1")]
    public void WithTheOddsPriceAHingeAt0Or100PercentIsRejectedSinceOddsCantMoveIt(string probability)
    {
        var e = Assert.Throws<ScenarioException>(() => TestScenario.Load(WithFate(Odds, Anchor("omen"), Anchor("turn", probability, hinge: true))));

        Assert.Contains(
            $"anchors[1].probability must be more than 0 and less than 1 for a hinge, since fate.odds can't move either, but is {probability}.",
            e.Message,
            StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("0.0001", true)]
    [InlineData("0.9999", true)]
    [InlineData("0", false)]
    [InlineData("1", false)]
    public void WithTheOddsPriceAHingeCanBeNearEitherEndAndAnyOtherAnchorAtIt(string probability, bool hinge)
    {
        var anchor = Assert.Single(TestScenario.Load(WithFate(Odds, Anchor("turn", probability, hinge))).Anchors);

        Assert.Equal(hinge, anchor.Hinge);
    }

    [Theory]
    [InlineData("")]
    [InlineData("\"source\": null,")]
    [InlineData("\"source\": \" \",")]
    public void WithTheOddsPriceEveryAnchorNeedsASource(string source)
    {
        string json = TestScenario.Replace(WithFate(Odds, Anchor("omen"), Anchor("turn")), "\"source\": \"a legend of the turn\",", source);

        var e = Assert.Throws<ScenarioException>(() => TestScenario.Load(json));

        Assert.Contains("anchors[1].source is needed, because the scenario has fate.odds.", e.Message, StringComparison.Ordinal);
    }

    /// <summary>An anchor's own fields say what it is, not what Fate pays, so the percentage price allows them all and asks for none.</summary>
    [Theory]
    [InlineData("\"hinge\": true", "1")]
    [InlineData("\"hinge\": true", "0")]
    [InlineData("\"hinge\": false", "1")]
    [InlineData("\"source\": \"a legend of the turn\"", "0.5")]
    public void WithThePercentagePriceAHingeCanBeAtAnyProbabilityAndNoAnchorNeedsASource(string field, string probability)
    {
        string anchor = $$"""{ "id": "turn", "name": "The turn", {{field}}, "probability": {{probability}}, "template": "{date}: the tide turns." }""";

        Assert.Single(TestScenario.Load(WithFate("""{ "budget": 12, "costPer10Points": 1 }""", anchor)).Anchors);
    }

    private static string Anchor(string id, string probability = "0.5", bool hinge = false) =>
        $$"""
        {
          "id": "{{id}}", "name": "The {{id}}", "hinge": {{(hinge ? "true" : "false")}}, "source": "a legend of the {{id}}",
          "probability": {{probability}}, "template": "{date}: {{id}} fires."
        }
        """;

    private static string WithFate(string fate, params string[] anchors) =>
        TestScenario.WithAnchors(TestScenario.Json("23 September 3018", "30 October 3018"), anchors)
            .Replace("\"endConditions\": [", $"\"fate\": {fate},\n  \"endConditions\": [", StringComparison.Ordinal);
}
