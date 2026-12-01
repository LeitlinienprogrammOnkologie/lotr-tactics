using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;

namespace LotrTactics.Tests.Factions;

/// <summary>
/// A faction can name a leader and a line of succession (spec "Faction leaders"). Both are optional, and the run starts
/// with the leader leading. Data that is wrong fails to load, naming the field.
/// </summary>
public class LeaderFileTests
{
    [Fact]
    public void AFactionsLeaderAndLineOfSuccessionLoadAndTheRunStartsWithTheLeaderLeading()
    {
        var scenario = SuccessionScenario.Load(SuccessionScenario.Json());

        var realm = scenario.Faction(SuccessionScenario.Realm);
        Assert.Equal("king", realm.Leader);
        Assert.Equal(["heir", "nephew"], realm.LineOfSuccession);
        Assert.Equal("warden", scenario.Faction(SuccessionScenario.Woods).Leader);
        Assert.Empty(scenario.Faction(SuccessionScenario.Woods).LineOfSuccession);

        var run = Run.Start(scenario, seed: 1);

        Assert.Equal("king", run.LeaderOf(SuccessionScenario.Realm));
        Assert.Equal("villain", run.LeaderOf(SuccessionScenario.Horde));
        Assert.Equal("warden", run.LeaderOf(SuccessionScenario.Woods));
    }

    [Fact]
    public void AFactionWithNoLeaderHasNoneAndAScenarioWithNoLeadersNeedsNoSuccessionTemplate()
    {
        string json = SuccessionScenario.Json(realmsLine: "")
            .Replace(", \"leader\": \"villain\"", "", StringComparison.Ordinal)
            .Replace(", \"leader\": \"warden\"", "", StringComparison.Ordinal)
            .Replace(SuccessionScenario.SuccessionTemplate + ",", "", StringComparison.Ordinal);

        var scenario = SuccessionScenario.Load(json);

        Assert.All(scenario.Factions, f => Assert.Null(f.Leader));
        Assert.Null(scenario.Templates.Succession);
        var run = Run.Start(scenario, seed: 1);
        Assert.Null(run.LeaderOf(SuccessionScenario.Realm));
        Assert.Throws<KeyNotFoundException>(() => run.LeaderOf("nobody"));
    }

    [Theory]
    [InlineData("\"leader\": \"king\"", "\"leader\": \"stranger\"", "factions[0].leader", "'stranger', who is not one of the scenario's characters")]
    [InlineData("[\"heir\", \"nephew\"]", "[\"heir\", \"stranger\"]", "factions[0].succession[1]", "'stranger', who is not one of the scenario's characters")]
    [InlineData("\"leader\": \"king\"", "\"leader\": \"villain\"", "factions[0].leader", "'villain', who is not a member of the faction 'realm'")]
    [InlineData("[\"heir\", \"nephew\"]", "[\"heir\", \"warden\"]", "factions[0].succession[1]", "'warden', who is not a member of the faction 'realm'")]
    [InlineData("[\"heir\", \"nephew\"]", "[\"king\", \"nephew\"]", "factions[0].succession[0]", "'king', who is named already in the faction's line")]
    [InlineData("[\"heir\", \"nephew\"]", "[\"heir\", \"heir\"]", "factions[0].succession[1]", "'heir', who is named already in the faction's line")]
    [InlineData("\"leader\": \"king\", ", "", "factions[0].succession", "\"leader\"")]
    [InlineData(SuccessionScenario.SuccessionTemplate + ",", "", "templates.succession", "is needed, because of factions[0].leader")]
    [InlineData("now leads {faction}", "now leads {place}", "templates.succession", "{place}")]
    public void InvalidLeadersLinesOfSuccessionAndSuccessionTemplatesAreRejectedWithTheirLocation(
        string valid, string invalid, string expectedLocation, string expectedReason)
    {
        string json = SuccessionScenario.Json();
        Assert.Contains(valid, json, StringComparison.Ordinal);

        var e = Assert.Throws<ScenarioException>(() => SuccessionScenario.Load(json.Replace(valid, invalid, StringComparison.Ordinal)));

        Assert.Contains("scenario.json", e.Message, StringComparison.Ordinal);
        Assert.Contains(expectedLocation, e.Message, StringComparison.Ordinal);
        Assert.Contains(expectedReason, e.Message, StringComparison.Ordinal);
    }
}
