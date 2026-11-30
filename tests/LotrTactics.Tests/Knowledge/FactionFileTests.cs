using LotrTactics.Core.Scenarios;

namespace LotrTactics.Tests.Knowledge;

/// <summary>A scenario lists its factions and their member characters. Data that is wrong fails to load.</summary>
public class FactionFileTests
{
    [Fact]
    public void AScenarioListsItsFactionsAndTheCharactersInThem()
    {
        var scenario = WatchScenario.Load(WatchScenario.Json());

        Assert.Equal([WatchScenario.Travellers, WatchScenario.Watchers], scenario.Factions.Select(f => f.Id));
        Assert.Equal("The watchers", scenario.Factions[1].Name);
        Assert.Equal(["watcher", "lookout"], scenario.Factions[1].Members);
        Assert.Equal(WatchScenario.Travellers, scenario.FactionOf("friend"));
        Assert.Equal(WatchScenario.Watchers, scenario.FactionOf("lookout"));
    }

    [Fact]
    public void ACharacterInNoFactionIsFactionless()
    {
        string json = WatchScenario.Json().Replace("\"members\": [\"watcher\", \"lookout\"] }", "\"members\": [\"watcher\"] }", StringComparison.Ordinal);

        var scenario = WatchScenario.Load(json);

        Assert.Null(scenario.FactionOf("lookout"));
    }

    [Theory]
    [InlineData("\"members\": [\"watcher\", \"lookout\"] }", "\"members\": [\"watcher\", \"stranger\"] }", "factions[1].members", "stranger")]
    [InlineData("\"members\": [\"watcher\", \"lookout\"] }", "\"members\": [\"watcher\", \"friend\"] }", "factions[1].members", "already in the faction 'travellers'")]
    [InlineData("{ \"id\": \"watchers\"", "{ \"id\": \"travellers\"", "factions[1].id", "travellers")]
    [InlineData("\"sightingAtPlace\": \"{date}: {searcher} spot {company} at {place}.\",", "", "templates.sightingAtPlace", "factions")]
    [InlineData("between {from} and {to}", "at {place}", "templates.sightingOnRoute", "{place}")]
    public void InvalidFactionsAndSightingTemplatesAreRejectedWithTheirLocation(string valid, string invalid, string expectedLocation, string expectedReason)
    {
        string json = WatchScenario.Json();
        Assert.Contains(valid, json, StringComparison.Ordinal);

        var e = Assert.Throws<ScenarioException>(() => WatchScenario.Load(json.Replace(valid, invalid, StringComparison.Ordinal)));

        Assert.Contains("scenario.json", e.Message, StringComparison.Ordinal);
        Assert.Contains(expectedLocation, e.Message, StringComparison.Ordinal);
        Assert.Contains(expectedReason, e.Message, StringComparison.Ordinal);
    }
}
