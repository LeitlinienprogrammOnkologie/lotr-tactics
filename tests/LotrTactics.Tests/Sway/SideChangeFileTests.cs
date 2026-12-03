using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Armies;
using LotrTactics.Tests.Runs;
using static LotrTactics.Tests.Sway.SideChangeScenario;
using Person = LotrTactics.Tests.Armies.LeaderScenario.Person;

namespace LotrTactics.Tests.Sway;

/// <summary>
/// What a scenario that can move a disposition needs, and may do, at load (spec "What a change of side does"). Its
/// characters can come to be on a side though none starts on one, so it needs the templates for encounters and the ending
/// rule. And factions can come to be on the same side or opposite sides though they start otherwise, so a capture goal on
/// a place another faction of the striver's side owns at the start, or the leader of an army an anchor adds from another
/// faction on another side at the start, loads: by the time it matters, the sides may be different.
/// </summary>
public class SideChangeFileTests
{
    [Theory]
    [InlineData("encounterAtPlace")]
    [InlineData("subdued")]
    [InlineData("escape")]
    public void AScenarioWhoseCharactersAllStartNeutralNeedsTheEncounterTemplatesOnceItCanMoveADisposition(string template)
    {
        string json = WithoutTemplate(SwayScenario.Json(west: 40, east: -40, woodfolk: 40), template);
        SwayScenario.Load(json);

        var e = Assert.Throws<ScenarioException>(() => SwayScenario.Load(json, SwayScenario.Anchor("rousing", SwayScenario.Shift(SwayScenario.Woodfolk, +20))));

        Assert.Contains($"templates.{template} is needed, because anchors[0].effects[0] can put characters on a side.", e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AScenarioWhoseCharactersAllStartNeutralNeedsTheEndingRulesTemplatesOnceItCanMoveADisposition()
    {
        string json = SwayScenario.Json(west: 40, east: -40, woodfolk: 40)
            .Replace("\"endConditions\": [", "\"endingRule\": { \"lastStandDays\": 2 },\n  \"endConditions\": [", StringComparison.Ordinal);
        SwayScenario.Load(json);

        var e = Assert.Throws<ScenarioException>(() => SwayScenario.Load(json, SwayScenario.Anchor("rousing", SwayScenario.Shift(SwayScenario.Woodfolk, +20))));

        Assert.Contains(
            "sides[0].templates.wins is needed, because anchors[0].effects[0] can put characters on a side, and no date end condition ends its runs before a last stand of 2 days can close.",
            e.Message,
            StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("encounterAtPlace")]
    [InlineData("subdued")]
    [InlineData("escape")]
    public void AScenarioWhoseCharactersAllStartNeutralNeedsTheEncounterTemplatesOnceItCanCorruptOne(string template)
    {
        string json = WithoutTemplate(SwayScenario.Json(west: 40, east: -40, woodfolk: 40), template);

        var e = Assert.Throws<ScenarioException>(() => SwayScenario.Load(json, SwayScenario.Anchor("whispers", SwayScenario.Corrupt("elder", "evil"))));

        Assert.Contains($"templates.{template} is needed, because anchors[0].effects[0] can put characters on a side.", e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AScenarioWhoseCharactersAllStartNeutralNeedsTheEndingRulesTemplatesOnceAWillItLowersCanCorruptOne()
    {
        string json = SwayScenario.Json(west: 40, east: -40, woodfolk: 40)
            .Replace("\"endConditions\": [", "\"endingRule\": { \"lastStandDays\": 2 },\n  \"endConditions\": [", StringComparison.Ordinal);

        var e = Assert.Throws<ScenarioException>(() => SwayScenario.Load(
            json, SwayScenario.Anchor("wound", """{ "kind": "adjustPool", "character": "elder", "pool": "will", "by": -100, "corruptsTo": "evil" }""")));

        Assert.Contains(
            "sides[0].templates.wins is needed, because anchors[0].effects[0] can put characters on a side, and no date end condition ends its runs before a last stand of 2 days can close.",
            e.Message,
            StringComparison.Ordinal);
    }

    [Fact]
    public void ACaptureGoalOnAPlaceAnotherFactionOfTheArmysSideOwnsAtTheStartLoadsOnceItsSideCanChange()
    {
        string json = Json(
            armies: [Capturing(ArmyScenario.Army("riders", "west", "ashford", goes: "brookend"))],
            places: [ArmyScenario.Place("brookend", owner: "hillfolk")],
            hillfolk: 80);

        var e = Assert.Throws<ScenarioException>(() => Load(json));
        Assert.Contains("armies[0].goals[0].place names 'brookend', which the army's own side owns already", e.Message, StringComparison.Ordinal);

        var scenario = Load(json, SwayScenario.Anchor("swaying", SwayScenario.Shift("hillfolk", -60), day: 25));
        Assert.Equal("riders", Assert.Single(scenario.Armies).Id);
    }

    [Fact]
    public void ACaptureGoalOnAPlaceTheArmysOwnFactionOwnsFailsToLoadEvenIfItsSideCanChange()
    {
        var e = Assert.Throws<ScenarioException>(() => Load(
            Json(armies: [Capturing(ArmyScenario.Army("riders", "west", "ashford", goes: "brookend"))], places: [ArmyScenario.Place("brookend", owner: "west")]),
            SwayScenario.Anchor("swaying", SwayScenario.Shift("west", -60), day: 25)));

        Assert.Contains("armies[0].goals[0].place names 'brookend', which the army's own side owns already", e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void TheLeaderOfAnArmyAnAnchorAddsMayStartOnAnotherSideOnceItsSideCanChangeAndLeadsItIfOnItsSideWhenItJoins()
    {
        // The captain, of the neutral hillfolk, is to lead the west's guard when an anchor adds it on the second day. The
        // hillfolk join the good side on the first.
        string muster = SwayScenario.Anchor("muster", $$"""{ "kind": "addArmy", "army": {{LeaderScenario.Led(ArmyScenario.Army("guard", "west", "ashford"), "captain")}} }""", day: 24);
        string json = Json(people: [new Person("captain", "hillfolk", "ashford")]);

        var e = Assert.Throws<ScenarioException>(() => Load(json, muster));
        Assert.Contains(
            "anchors[0].effects[0].army.leader names 'captain', who is on the neutral side, but the army's faction 'west' is on the good side.",
            e.Message,
            StringComparison.Ordinal);

        var run = Run.Start(Load(json, SwayScenario.Anchor("rousing", SwayScenario.Shift("hillfolk", +60), day: 23), muster), seed: 1);
        run.SimulateTicks(2);

        Assert.Equal("captain", run.Armies.Single().Leader);
    }

    private static string WithoutTemplate(string json, string template)
    {
        int start = json.IndexOf($"\"{template}\":", StringComparison.Ordinal);
        int end = json.IndexOf('\n', start);
        return json.Remove(start, end - start + 1);
    }
}
