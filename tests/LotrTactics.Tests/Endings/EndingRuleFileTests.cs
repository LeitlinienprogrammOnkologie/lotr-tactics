using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;

namespace LotrTactics.Tests.Endings;

/// <summary>
/// A scenario's <c>"endingRule"</c> sets how long a last stand lasts and how long the stall rule waits, 90 and 365 days
/// unless it says otherwise (design §10, §16), and the closing entries of the ways the ending rule ends a run.
/// </summary>
public class EndingRuleFileTests
{
    [Fact]
    public void TheLastStandLasts90DaysAndTheStallRuleWaits365UnlessTheScenarioSaysOtherwise()
    {
        var scenario = EndingScenario.Load(EndingScenario.Json());

        Assert.Equal((90, 365), (scenario.EndingRule.LastStandDays, scenario.EndingRule.StallDays));
    }

    [Fact]
    public void TheScenarioCanSetTheLengthsOfTheLastStandAndTheStallRule()
    {
        var scenario = EndingScenario.Load(EndingScenario.Json(lengths: "\"lastStandDays\": 3, \"stallDays\": 20,"));

        Assert.Equal((3, 20), (scenario.EndingRule.LastStandDays, scenario.EndingRule.StallDays));
    }

    [Theory]
    [InlineData("\"lastStandDays\": 3,", "\"lastStandDays\": -1,", "endingRule.lastStandDays", "0 or more")]
    [InlineData("\"stallDays\": 20,", "\"stallDays\": 0,", "endingRule.stallDays", "1 or more")]
    [InlineData("and the run is a draw.", "at {place}.", "endingRule.templates.draw", "{place}")]
    [InlineData("\"undecided\"", "\"stalemate\"", "stalemate", "")]
    public void InvalidLengthsAndTemplatesAreRejectedWithTheirLocation(string valid, string invalid, string expectedLocation, string expectedReason)
    {
        string json = EndingScenario.Json(lengths: "\"lastStandDays\": 3, \"stallDays\": 20,");
        Assert.Contains(valid, json, StringComparison.Ordinal);

        var e = Assert.Throws<ScenarioException>(() => EndingScenario.Load(json.Replace(valid, invalid, StringComparison.Ordinal)));

        Assert.Contains("scenario.json", e.Message, StringComparison.Ordinal);
        Assert.Contains(expectedLocation, e.Message, StringComparison.Ordinal);
        Assert.Contains(expectedReason, e.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("goodWins")]
    [InlineData("evilWins")]
    [InlineData("draw")]
    public void AScenarioWithCharactersOnSidesNeedsTheClosingEntriesOfALastStandItsRunsCanReach(string ending)
    {
        string json = EndingScenario.Json(endings: [.. EndingScenario.EveryEnding.Where(e => e != ending)]);

        var e = Assert.Throws<ScenarioException>(() => EndingScenario.Load(json));

        Assert.Contains($"endingRule.templates.{ending} is needed", e.Message, StringComparison.Ordinal);
        Assert.Contains("90 days", e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AScenarioNeedsTheUndecidedEntryIfItsRunsCanReachTheStallRule()
    {
        string json = EndingScenario.Json(endings: ["goodWins", "evilWins", "draw"]);

        var e = Assert.Throws<ScenarioException>(() => EndingScenario.Load(json));

        Assert.Contains("endingRule.templates.undecided is needed", e.Message, StringComparison.Ordinal);
        Assert.Contains("365 days", e.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(37, 37, new string[0])]
    [InlineData(36, 37, new[] { "goodWins", "evilWins", "draw" })]
    [InlineData(37, 36, new[] { "undecided" })]
    public void AClosingEntryARunCannotReachBeforeADateEndConditionEndsItIsNotNeeded(int lastStandDays, int stallDays, string[] needed)
    {
        // The deadline, 30 October 3018, ends every run on tick 37, before the ending rule is checked that day.
        string Json(IReadOnlyList<string> endings) =>
            EndingScenario.Json(
                lengths: $"\"lastStandDays\": {lastStandDays}, \"stallDays\": {stallDays},", deadline: "30 October 3018", endings: endings);

        var scenario = EndingScenario.Load(Json(needed));

        Assert.Equal(needed.Contains("draw"), scenario.EndingRule.Templates.Draw is not null);
        foreach (string ending in needed)
        {
            Assert.Throws<ScenarioException>(() => EndingScenario.Load(Json([.. needed.Where(e => e != ending)])));
        }
    }

    [Fact]
    public void AScenarioWithNoOneOnASideNeedsOnlyTheUndecidedEntry()
    {
        var scenario = EndingScenario.Load(EndingScenario.Json(travellersDisposition: 0, huntersDisposition: 0, endings: ["undecided"]));

        Assert.NotNull(scenario.EndingRule.Templates.Undecided);
        Assert.Null(scenario.EndingRule.Templates.GoodWins);
    }

    [Theory]
    [InlineData(", \"endConditions\": []")]
    [InlineData("")]
    public void AScenarioNeedsNoEndConditionsSinceTheEndingRuleEndsEveryRun(string endConditions)
    {
        // The walkers wait at Ashford and the riders at Coldwell, so they never meet, until the stall rule ends the run.
        string json = EndingScenario.Json(ridersAt: "coldwell");
        json = json[..json.IndexOf("\"endConditions\"", StringComparison.Ordinal)].TrimEnd().TrimEnd(',') + endConditions + "\n}";

        var scenario = EndingScenario.Load(json);
        var run = Run.Complete(scenario, seed: 1);

        Assert.Empty(scenario.EndConditions);
        Assert.Equal((EndingRule.Undecided, 365), (run.EndedBy, run.Tick));
    }

    [Theory]
    [InlineData("good-wins")]
    [InlineData("evil-wins")]
    [InlineData("draw")]
    [InlineData("undecided")]
    public void NoEndConditionMayTakeTheIdOfOneOfTheEndingRulesOwnEndings(string id)
    {
        string json = EndingScenario.Json().Replace("\"id\": \"deadline\"", $"\"id\": \"{id}\"", StringComparison.Ordinal);

        var e = Assert.Throws<ScenarioException>(() => EndingScenario.Load(json));

        Assert.Contains("endConditions[0].id", e.Message, StringComparison.Ordinal);
        Assert.Contains("ending rule", e.Message, StringComparison.Ordinal);
    }
}
