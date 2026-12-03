using LotrTactics.Core.Incidents;
using LotrTactics.Core.Maps;
using LotrTactics.Core.Runs;
using LotrTactics.Tests.Armies;
using LotrTactics.Tests.Runs;
using LotrTactics.Tests.Scenarios;
using LotrTactics.Tests.Sway;

namespace LotrTactics.Tests.Incidents;

/// <summary>
/// Armies meet incidents too, after the companies (design §4.1). The scenarios are <see cref="ArmyIncidentScenario"/>s
/// on the test travel map, where the west (good) and the east (evil) field armies and each day brings an incident to
/// every company and army that has one to meet.
/// </summary>
public class ArmyIncidentTests
{
    [Fact]
    public void AnArmyPassingThroughAPlaceMeetsItsIncidentAndOnlyItsFactionKnows()
    {
        // The host marches from Ashford for Coldwell and passes through Brookend on the second day; the horde waits at
        // Dunmere, and never comes to Brookend.
        var scenario = ArmyIncidentScenario.Load(
            ArmyScenario.Json(armies: [ArmyScenario.Army("host", "west", "ashford", goes: "coldwell"), ArmyScenario.Army("horde", "east", "dunmere")]),
            IncidentScenario.File(("brookend", ArmyIncidentScenario.Incident("drums", "army"))));
        var run = Run.Start(scenario, seed: 1);

        run.SimulateTicks(2);

        Assert.Equal([new IncidentMet("drums", 1, "host")], run.Incidents);
        var entry = Assert.Single(run.Chronicle.Entries, e => string.Equals(e.Kind, "incident", StringComparison.Ordinal));
        Assert.Equal("24 September 3018: The host meet the drums at Brookend.", entry.Text);
        Assert.Equal(["west"], entry.KnownTo);
    }

    [Fact]
    public void CompaniesNeverMeetArmyIncidentsAndArmiesNeverMeetCompanyIncidents()
    {
        // The scouts and the host both stand at Ashford, where there is one incident for each.
        var scenario = ArmyIncidentScenario.Load(
            ArmyScenario.Json(armies: [ArmyScenario.Army("host", "west", "ashford")], scouts: new ArmyScenario.Scouts("west", "ashford")),
            IncidentScenario.Here(ArmyIncidentScenario.Incident("drums", "army"), ArmyIncidentScenario.Incident("letter", "company")));
        var run = Run.Start(scenario, seed: 1);

        run.SimulateTicks(3);

        Assert.Equal([new IncidentMet("letter", 0, "scouts"), new IncidentMet("drums", 0, "host")], run.Incidents);
    }

    [Fact]
    public void ACompanyMarchingWithAnArmyMeetsNoIncidentOfItsOwnButItsArmyDoes()
    {
        // The king leads the host from Ashford, so the king's company marches with it. Either can meet either incident.
        var scenario = ArmyIncidentScenario.Load(
            LeaderScenario.JsonWithPeople(
                [LeaderScenario.Led(ArmyScenario.Army("host", "west", "ashford"), "king")],
                [new LeaderScenario.Person("king", "west", "ashford")]),
            IncidentScenario.Here(ArmyIncidentScenario.Incident("drums", null), ArmyIncidentScenario.Incident("letter", null)));
        var run = Run.Start(scenario, seed: 1);

        run.SimulateTicks(3);

        Assert.Equal(["host", "host"], run.Incidents.Select(i => i.Subject));
    }

    [Theory]
    [InlineData(1000, 80, -0.1, -5, 900, 75)]
    [InlineData(1000, 80, 0.1, 5, 1100, 85)]
    [InlineData(1000, 98, 0.05, 5, 1050, 100)]
    [InlineData(1000, 33, -0.05, -10, 950, 30)]
    [InlineData(1000, 25, -0.05, -10, 950, 25)]
    [InlineData(5, 80, -0.1, -5, 4, 75)]
    [InlineData(1, 80, -0.1, -5, 1, 75)]
    public void AdjustArmyMovesStrengthByAFractionAndMoraleByAnAmountButNeverBelow1OrTheBreakThreshold(
        int strength, double morale, double strengthBy, double moraleBy, int expectedStrength, double expectedMorale)
    {
        // The host breaks below a morale of 30.
        var scenario = ArmyIncidentScenario.Load(
            ArmyScenario.Json(
                armies: [ArmyScenario.Army("host", "west", "ashford", strength, morale)],
                battles: ArmyScenario.BattleSection(breakThreshold: 30, routThreshold: 10)),
            IncidentScenario.Here(ArmyIncidentScenario.Incident("drums", "army", ArmyIncidentScenario.AdjustArmy(strengthBy, moraleBy))));
        var run = Run.Start(scenario, seed: 1);

        run.SimulateTick();

        var host = Assert.Single(run.Armies);
        Assert.Equal((expectedStrength, expectedMorale), (host.Strength, host.Morale));
    }

    [Fact]
    public void AnArmyMeetingAnIncidentForEitherHasItsEntryButNoMembersPoolsToMove()
    {
        var scenario = ArmyIncidentScenario.Load(
            ArmyScenario.Json(armies: [ArmyScenario.Army("host", "west", "ashford")]),
            IncidentScenario.Here(ArmyIncidentScenario.Incident("rain", null, IncidentScenario.AdjustPool("hope", -10))));
        var run = Run.Start(scenario, seed: 1);

        run.SimulateTick();

        Assert.Equal([new IncidentMet("rain", 0, "host")], run.Incidents);
        Assert.Equal(
            "23 September 3018: The host meet the rain at Ashford.",
            Assert.Single(run.Chronicle.Entries, e => string.Equals(e.Kind, "incident", StringComparison.Ordinal)).Text);
    }

    [Fact]
    public void AnArmyNeverMeetsAnIncidentThatNamesOneOfItsMembers()
    {
        string letter = IncidentScenario.Incident(
            "letter", IncidentScenario.AdjustPool("hope", 5, who: "one"), template: "{date}: {character} of {subject} gets a letter at {place}.");
        var scenario = ArmyIncidentScenario.Load(
            ArmyScenario.Json(armies: [ArmyScenario.Army("host", "west", "ashford")]),
            IncidentScenario.Here(letter));
        var run = Run.Start(scenario, seed: 1);

        run.SimulateTick();

        Assert.Empty(run.Incidents);
    }

    [Fact]
    public void AnArmyThatEndsTheDayOnARouteMeetsNoPlaceIncident()
    {
        // The host marches from Ashford for Brookend, a day and a half away, so it ends the first day on the way.
        var scenario = ArmyIncidentScenario.Load(
            ArmyScenario.Json(armies: [ArmyScenario.Army("host", "west", "ashford", goes: "brookend")]),
            IncidentScenario.File(("ashford", ArmyIncidentScenario.Incident("drums", "army")), ("brookend", ArmyIncidentScenario.Incident("dust", "army"))));
        var run = Run.Start(scenario, seed: 1);

        run.SimulateTick();

        Assert.IsType<OnRoute>(Assert.Single(run.Armies).Position);
        Assert.Empty(run.Incidents);
    }

    [Fact]
    public void AnArmyOnARouteMeetsACommonIncidentForArmiesThatAllowsItsRoutesTerrain()
    {
        // The host marches from Ashford for Brookend by road, a day and a half away, so it ends the first day on the way.
        // The scouts stay at Ashford, where they could meet the road incident if it were not for armies alone.
        string onTheRoad = IncidentScenario.With(
            IncidentScenario.Incident("dust", template: "{date}: {subject} meet the {id} between {from} and {to}."),
            "\"where\": \"route\", \"terrain\": [\"road\"], \"subject\": \"army\"");
        string inTheMarsh = IncidentScenario.With(
            IncidentScenario.Incident("midges", template: "{date}: {subject} meet the {id} between {from} and {to}."),
            "\"where\": \"route\", \"terrain\": [\"marsh\"]");
        var scenario = ArmyIncidentScenario.Load(
            ArmyScenario.Json(
                armies: [ArmyScenario.Army("host", "west", "ashford", goes: "brookend")], scouts: new ArmyScenario.Scouts("west", "ashford")),
            IncidentScenario.FileWithCommon($"{onTheRoad}, {inTheMarsh}"));
        var run = Run.Start(scenario, seed: 1);

        run.SimulateTick();

        Assert.Equal([new IncidentMet("dust", 0, "host")], run.Incidents);
        Assert.Equal(
            "23 September 3018: The host meet the dust between Ashford and Brookend.",
            Assert.Single(run.Chronicle.Entries, e => string.Equals(e.Kind, "incident", StringComparison.Ordinal)).Text);
    }

    [Fact]
    public void AnIncidentForOneSideIsMetOnlyByThatSidesArmies()
    {
        var scenario = ArmyIncidentScenario.Load(
            ArmyScenario.Json(armies: [ArmyScenario.Army("host", "west", "ashford"), ArmyScenario.Army("horde", "east", "ashford")]),
            IncidentScenario.FileWithCommon(IncidentScenario.With(IncidentScenario.Incident("deserters"), "\"where\": \"place\", \"side\": \"evil\", \"subject\": \"army\"")));
        var run = Run.Start(scenario, seed: 1);

        run.SimulateTick();

        Assert.Equal([new IncidentMet("deserters", 0, "horde")], run.Incidents);
    }

    [Fact]
    public void AnArmyOnNoSideMeetsOnlyIncidentsWithoutASideFilter()
    {
        var scenario = ArmyIncidentScenario.Load(ArmyScenario.Json(armies: [ArmyScenario.Army("band", "hillfolk", "ashford")]), SidedIncidents);
        var run = Run.Start(scenario, seed: 1);

        for (int tick = 0; tick < 3; tick++)
        {
            run.SimulateTick();
        }

        Assert.NotEmpty(run.Incidents);
        Assert.All(run.Incidents, i => Assert.Equal("dust", i.Incident));
    }

    [Fact]
    public void AnArmyMeetsTheIncidentsOfTheSideItsFactionIsOnThatDay()
    {
        string json = TestScenario.WithAnchors(
            TestScenario.Replace(
                TestScenario.Replace(ArmyScenario.Json(armies: [ArmyScenario.Army("band", "hillfolk", "ashford")]), TestScenario.Sides, TestScenario.JoinableSides),
                "\"templates\": {",
                "\"templates\": { \"effectSkipped\": \"{date}: part of {anchor} comes to nothing for {subject}.\", " + SwayScenario.SideTemplates),
            EffectScenario.Anchor("bribe", effects: """{ "kind": "shiftDisposition", "faction": "hillfolk", "awayFrom": "good", "by": 100 }"""));
        var run = Run.Start(ArmyIncidentScenario.Load(json, SidedIncidentsWithoutDust), seed: 1);

        run.SimulateTick();

        Assert.Equal([new IncidentMet("looters", 0, "band")], run.Incidents);
    }

    /// <summary>Common incidents at places: one for the good side, one for the evil side, and one, the dust, for either.</summary>
    private static string SidedIncidents =>
        IncidentScenario.FileWithCommon(string.Join(
            ", ",
            IncidentScenario.With(IncidentScenario.Incident("deserters"), "\"where\": \"place\", \"side\": \"good\""),
            IncidentScenario.With(IncidentScenario.Incident("looters"), "\"where\": \"place\", \"side\": \"evil\""),
            IncidentScenario.With(IncidentScenario.Incident("dust"), "\"where\": \"place\"")));

    /// <summary>Common incidents at places: one for the good side and one for the evil side.</summary>
    private static string SidedIncidentsWithoutDust =>
        IncidentScenario.FileWithCommon(string.Join(
            ", ",
            IncidentScenario.With(IncidentScenario.Incident("deserters"), "\"where\": \"place\", \"side\": \"good\""),
            IncidentScenario.With(IncidentScenario.Incident("looters"), "\"where\": \"place\", \"side\": \"evil\"")));
}
