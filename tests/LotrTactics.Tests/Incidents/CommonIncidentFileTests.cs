using LotrTactics.Core.Factions;
using LotrTactics.Core.Incidents;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Scenarios;

namespace LotrTactics.Tests.Incidents;

/// <summary>
/// An incidents file's common incidents (design §4.1): they follow the place incidents, say where and to which side they
/// can happen, and wrong ones are rejected with where they are. The scenario's section sets their cooldown.
/// </summary>
public class CommonIncidentFileTests
{
    private static string Common =>
        string.Join(
            ", ",
            IncidentScenario.With(
                IncidentScenario.Incident("wolves", template: "{date}: wolves near {subject} between {from} and {to}.", weight: "2"),
                """ "where": "route", "terrain": ["forest", "marsh"], "side": "good" """),
            IncidentScenario.With(IncidentScenario.Incident("gossip", template: "{date}: gossip at {place}."), """ "where": "place" """),
            IncidentScenario.Incident("crows", template: "{date}: crows over {subject}."));

    private static string File => IncidentScenario.FileWithCommon(Common, ("ashford", IncidentScenario.Incident("rain")));

    private static string Json(string cooldown = "5") =>
        IncidentScenario.Section(Runs.EffectScenario.Json(), $$"""{ "file": "incidents.json", "dailyChance": 1, "cooldown": {{cooldown}} }""");

    [Fact]
    public void CommonIncidentsLoadAfterThePlaceIncidentsWithTheirFiltersAndTheCooldown()
    {
        var rules = IncidentScenario.Load(Json(), File).Incidents;

        Assert.Equal(5, rules.Cooldown);
        Assert.Equal(["rain", "wolves", "gossip", "crows"], rules.Incidents.Select(i => i.Id));
        var wolves = rules.Incidents[1];
        Assert.Equal((null, 2.0), (wolves.Place, wolves.Weight));
        Assert.Equal(3, wolves.Filters.Count);
        Assert.IsType<OnARoute>(wolves.Filters[0]);
        Assert.Equal(["forest", "marsh"], Assert.IsType<OnTerrain>(wolves.Filters[1]).Terrains);
        Assert.Equal(new OnSide(TestSides.Good), wolves.Filters[2]);
        Assert.Equal([new AtAPlace()], rules.Incidents[2].Filters);
        Assert.Empty(rules.Incidents[3].Filters);
    }

    [Fact]
    public void WithoutACooldownACommonIncidentRestsOnlyForTheDayItHappens()
    {
        var rules = IncidentScenario.Load(IncidentScenario.Json(), File).Incidents;

        Assert.Equal(0, rules.Cooldown);
    }

    [Theory]
    [InlineData("\"forest\", \"marsh\"", "\"forest\", \"lava\"", "common[0].terrain[1] names 'lava', which is not the terrain of any route on the map 'Test map'.")]
    [InlineData("\"forest\", \"marsh\"", "", "common[0].terrain must list at least one terrain.")]
    [InlineData("\"where\": \"route\"", "\"where\": \"sea\"", "common[0].where must be \"place\", \"route\" or \"either\", but is 'sea'.")]
    [InlineData("\"side\": \"good\"", "\"side\": \"neutral\"", "common[0].side names 'neutral', which is not one of the scenario's sides ('good', 'evil') or \"either\".")]
    [InlineData("\"weight\": 2", "\"weight\": -1", "common[0].weight must be more than 0, but is -1.")]
    [InlineData("\"id\": \"crows\"", "\"id\": \"rain\"", "common[2].id must be present and unique, but is 'rain'.")]
    [InlineData("crows over {subject}", "crows over {place}", "common[2].template: ")]
    [InlineData("gossip at {place}", "gossip between {from} and {to}", "common[1].template: ")]
    [InlineData("\"id\": \"rain\"", "\"where\": \"route\", \"id\": \"rain\"", "places.ashford[0] has \"where\" or \"terrain\", which only a common incident may have")]
    public void AWrongCommonIncidentIsRejectedWithWhereItIs(string valid, string invalid, string expected)
    {
        string file = File.Replace(valid, invalid, StringComparison.Ordinal);
        Assert.NotEqual(File, file);

        var e = Assert.Throws<ScenarioException>(() => IncidentScenario.Load(Json(), file));

        Assert.Contains("incidents.json' is not valid: " + expected, e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ANegativeCooldownIsRejected()
    {
        var e = Assert.Throws<ScenarioException>(() => IncidentScenario.Load(Json(cooldown: "-1"), File));

        Assert.EndsWith("is not valid: incidents.cooldown must be 0 or more, but is -1.", e.Message, StringComparison.Ordinal);
    }
}
