using LotrTactics.Core.Armies;
using LotrTactics.Core.Maps;
using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Scenarios;
using static LotrTactics.Tests.Armies.ArmyScenario;

namespace LotrTactics.Tests.Armies;

/// <summary>
/// A scenario can field armies, each with an id, a name, a faction, a strength, a morale from 0 to 100, a place, a march
/// pace and goals (design §5, spec "World model additions"). A run starts with them where the scenario puts them.
/// </summary>
public class ArmyFileTests
{
    [Fact]
    public void ARunStartsWithTheScenariosArmiesWhereTheScenarioPutsThem()
    {
        var scenario = Load(Json(armies: [
            Army("riders", "west", "ashford", strength: 600, morale: 90, marchPace: 0.5m),
            Army("raiders", "east", "coldwell", strength: 2000, morale: 70)]));

        var run = Run.Start(scenario, seed: 1);

        Assert.Equal(
            [("riders", "The riders", "west", 600, 90.0, 0.5m, (Position)new AtPlace("ashford")),
             ("raiders", "The raiders", "east", 2000, 70.0, 1m, new AtPlace("coldwell"))],
            run.Armies.Select(a => (a.Id, a.Name, a.Faction, a.Strength, a.Morale, a.MarchPace, a.Position)));
    }

    [Fact]
    public void ARunStartsWithThePlaceOwnersAndFortificationsTheScenarioGives()
    {
        var scenario = Load(Json(places: [Place("brookend", owner: "west", fortifications: 3), Place("dunmere", fortifications: 1)]));

        var run = Run.Start(scenario, seed: 1);

        Assert.Equal(
            [("ashford", null, 0), ("brookend", "west", 3), ("coldwell", null, 0), ("dunmere", (string?)null, 1)],
            new[] { "ashford", "brookend", "coldwell", "dunmere" }.Select(p => (p, run.OwnerOf(p), run.FortificationsOf(p))));
    }

    [Fact]
    public void AnArmyStartsWithFullMoraleAndAMarchPaceOf1UnlessTheScenarioSaysOtherwise()
    {
        string json = Json(armies: [Army("riders", "west", "ashford")])
            .Replace("\"morale\": 80,", "", StringComparison.Ordinal)
            .Replace("\"marchPace\": 1,", "", StringComparison.Ordinal);

        var army = Assert.Single(Run.Start(Load(json), seed: 1).Armies);

        Assert.Equal((100.0, 1m), (army.Morale, army.MarchPace));
    }

    [Theory]
    [InlineData("\"faction\": \"east\"", "\"faction\": \"north\"", "armies[1].faction", "'north', which is not one of the scenario's factions")]
    [InlineData("\"at\": \"coldwell\"", "\"at\": \"nowhere\"", "armies[1].at", "'nowhere', which is not a place on the map")]
    [InlineData("\"strength\": 2000", "\"strength\": -1", "armies[1].strength", "must be 0 or more, but is -1")]
    [InlineData("\"morale\": 70", "\"morale\": -5", "armies[1].morale", "must be from 0 to 100, but is -5")]
    [InlineData("\"morale\": 70", "\"morale\": 101", "armies[1].morale", "must be from 0 to 100, but is 101")]
    [InlineData("\"marchPace\": 1.5", "\"marchPace\": 0", "armies[1].marchPace", "must be more than 0, but is 0")]
    [InlineData("\"marchPace\": 1.5", "\"marchPace\": -1", "armies[1].marchPace", "must be more than 0, but is -1")]
    [InlineData("\"id\": \"raiders\"", "\"id\": \"riders\"", "armies[1].id", "must be present and unique, but is 'riders'")]
    [InlineData("\"place\": \"coldwell\", \"weight\"", "\"place\": \"nowhere\", \"weight\"", "armies[1].goals[0].place", "'nowhere', which is not a place on the map")]
    [InlineData("\"place\": \"brookend\", \"owner\"", "\"place\": \"nowhere\", \"owner\"", "places[0].place", "'nowhere', which is not a place on the map")]
    [InlineData("\"owner\": \"west\"", "\"owner\": \"north\"", "places[0].owner", "'north', which is not one of the scenario's factions")]
    [InlineData("\"fortifications\": 3", "\"fortifications\": -1", "places[0].fortifications", "must be 0 or more, but is -1")]
    [InlineData("\"place\": \"dunmere\"", "\"place\": \"brookend\"", "places[1].place", "'brookend', which is already listed at places[0]")]
    public void BadArmyAndPlaceDataFailsToLoadNamingTheField(string valid, string invalid, string expectedLocation, string expectedReason)
    {
        string json = Json(
            armies: [Army("riders", "west", "ashford"), Army("raiders", "east", "coldwell", strength: 2000, morale: 70, marchPace: 1.5m, goes: "coldwell")],
            places: [Place("brookend", owner: "west", fortifications: 3), Place("dunmere")]);
        Assert.Contains(valid, json, StringComparison.Ordinal);

        var e = Assert.Throws<ScenarioException>(() => Load(json.Replace(valid, invalid, StringComparison.Ordinal)));

        Assert.Contains("scenario.json", e.Message, StringComparison.Ordinal);
        Assert.Contains(expectedLocation, e.Message, StringComparison.Ordinal);
        Assert.Contains(expectedReason, e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AnArmyIdMustNotBeACompanysId()
    {
        string json = TestScenario.TravelJson(walkerGoes: null)
            .Replace(
                "\"endConditions\": [",
                $"\"armies\": [ {Army("walkers", "none", "ashford")} ],\n  \"endConditions\": [",
                StringComparison.Ordinal);

        var e = Assert.Throws<ScenarioException>(() => TestScenario.Load(json, TestScenario.TravelMap));

        Assert.Contains("armies[0].id must be present and unique, but is 'walkers'", e.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("armyDeparture")]
    [InlineData("armyArrival")]
    [InlineData("armySightingAtPlace")]
    [InlineData("armySightingOnRoute")]
    public void AScenarioWithArmiesNeedsTheirTemplates(string template)
    {
        string json = Json(armies: [Army("riders", "west", "ashford")]);
        int start = json.IndexOf($"\"{template}\"", StringComparison.Ordinal);
        int end = json.IndexOf('\n', start);

        var e = Assert.Throws<ScenarioException>(() => Load(json.Remove(start, end - start + 1)));

        Assert.Contains($"templates.{template} is needed, because the scenario has armies", e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void TheArmyDetectionBonusMustNotBeNegative()
    {
        var e = Assert.Throws<ScenarioException>(() => Load(Json(battles: """{ "armyDetectionBonus": -1 }""")));

        Assert.Contains("scenario.json", e.Message, StringComparison.Ordinal);
        Assert.Contains("battles.armyDetectionBonus must be 0 or more, but is -1.", e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AScenarioWithoutTheArmyDetectionBonusHasOneOf20()
    {
        Assert.Equal(20, Load(Json()).Battles.ArmyDetectionBonus);
        Assert.Equal(20, Load(Json(battles: "{ }")).Battles.ArmyDetectionBonus);
        Assert.Equal(7.5, Load(Json(battles: """{ "armyDetectionBonus": 7.5 }""")).Battles.ArmyDetectionBonus);
    }

    [Fact]
    public void AnArmyCannotStriveToHuntYet()
    {
        string json = Json(armies: [Army("riders", "west", "ashford", goes: "coldwell")]).Replace(
            "{ \"kind\": \"reachPlace\", \"place\": \"coldwell\", \"weight\": 1 }",
            "{ \"kind\": \"hunt\", \"item\": \"ring\", \"staleAfter\": 1, \"searchWidening\": 1, \"weight\": 1 }",
            StringComparison.Ordinal);

        var e = Assert.Throws<ScenarioException>(() => Load(json));

        Assert.Contains("armies[0].goals[0] has a kind an army cannot strive for yet", e.Message, StringComparison.Ordinal);
    }
}
