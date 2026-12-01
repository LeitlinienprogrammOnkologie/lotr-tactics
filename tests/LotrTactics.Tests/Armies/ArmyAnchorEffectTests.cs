using LotrTactics.Core.Armies;
using LotrTactics.Core.Decisions;
using LotrTactics.Core.Maps;
using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Runs;
using LotrTactics.Tests.Scenarios;
using static LotrTactics.Tests.Armies.ArmyScenario;

namespace LotrTactics.Tests.Armies;

/// <summary>
/// Anchors can change the armies (design §4, spec "Anchors"): add one at a place, remove one, adjust one's strength or
/// morale, or rewrite its goals. An effect on an army that is not in the run is skipped and noted, and the anchor's other effects still apply.
/// The scenarios are <see cref="ArmyScenario"/>s whose anchors (<see cref="EffectScenario.Anchor"/>) fire at the end of
/// the first day.
/// </summary>
public class ArmyAnchorEffectTests
{
    [Fact]
    public void AnAnchorCanAddAnArmyAtAPlaceWhereItAppearsOnTheDayTheAnchorFires()
    {
        var run = Run.Start(
            LoadWith(
                [],
                EffectScenario.Anchor(
                    "muster",
                    $$"""{ "kind": "addArmy", "army": {{Army("riders", "west", "brookend", strength: 600, morale: 90, marchPace: 0.5m, goes: "coldwell")}} }""")),
            seed: 1);

        run.SimulateTick();

        var riders = Assert.Single(run.Armies);
        Assert.Equal(
            ("riders", "The riders", "west", 600, 90.0, 0.5m, (Position)new AtPlace("brookend")),
            (riders.Id, riders.Name, riders.Faction, riders.Strength, riders.Morale, riders.MarchPace, riders.Position));
        Assert.Equal(
            [
                "23 September 3018: muster fires. [west]",
                "23 September 3018: The riders appear at Brookend. [west]",
                "23 September 3018: The riders take Brookend for The West. [west]",
            ],
            run.Chronicle.Entries.Skip(1).Select(Known));

        // From the next day the army marches by its goals, at its own pace: the day's road to Coldwell takes it half a day.
        run.SimulateTick();
        Assert.Equal(new AtPlace("coldwell"), Assert.Single(run.Armies).Position);
    }

    [Fact]
    public void AnAnchorCanRemoveAnArmyWhichLeavesTheRunWithAChronicleEntry()
    {
        var run = Run.Start(
            LoadWith(
                [Army("riders", "west", "ashford"), Army("raiders", "east", "coldwell")],
                EffectScenario.Anchor("forest", """{ "kind": "removeArmy", "army": "raiders" }""")),
            seed: 1);

        run.SimulateTick();

        Assert.Equal(["riders"], run.Armies.Select(a => a.Id));
        Assert.Equal(
            [
                "23 September 3018: forest fires. [east]",
                "23 September 3018: The raiders are gone from the war. [east]",
                "23 September 3018: The riders take Ashford for The West. [west]",
            ],
            run.Chronicle.Entries.Skip(1).Select(Known));
    }

    [Fact]
    public void AnArmyAnAnchorRemovesFromABattleEndsTheBattleThatDayAndCountsAsBrokenByRemoval()
    {
        // Without noise, at a casualty rate of 0.1, each side loses 100 in the first round, and 10 morale.
        var run = Run.Start(
            Load(TestScenario.WithAnchors(
                WithEffectTemplates(Json(
                    armies: [Army("guard", "west", "brookend", morale: 100), Army("raiders", "east", "brookend", morale: 100)],
                    battles: BattleSection(casualtyRate: 0.1, noise: 0))),
                EffectScenario.Anchor("forest", """{ "kind": "removeArmy", "army": "raiders" }""", preconditions: """{ "kind": "battleAt", "place": "brookend" }"""))),
            seed: 1);

        run.SimulateTick();

        // After the guard and the raiders sight each other:
        Assert.Equal(
            [
                "23 September 3018: battle is joined at Brookend. [west, east]",
                "23 September 3018: forest fires. [east]",
                "23 September 3018: The raiders are gone from the war. [east]",
                "23 September 3018: the battle at Brookend ends after 1 days; the good side lost 100 and the evil side 100. [west, east]",
                "23 September 3018: The guard take Brookend for The West. [west]",
            ],
            run.Chronicle.Entries.Skip(3).Select(Known));
        Assert.Equal([new BrokenArmy("raiders", "east", "brookend", Broken.Removed, 0, Strength: 900, Morale: 90)], run.BrokenArmies);
    }

    [Fact]
    public void AnArmyAnAnchorRemovesOnARouteCountsAsRemovedWithNoPlace()
    {
        // The raiders set out from Coldwell for Brookend, a day away, and are half way there when the forest fires.
        var run = Run.Start(
            LoadWith(
                [Army("raiders", "east", "coldwell", strength: 500, morale: 60, marchPace: 2, goes: "brookend")],
                EffectScenario.Anchor("forest", """{ "kind": "removeArmy", "army": "raiders" }""")),
            seed: 1);

        run.SimulateTick();

        Assert.Equal([new BrokenArmy("raiders", "east", null, Broken.Removed, 0, Strength: 500, Morale: 60)], run.BrokenArmies);
    }

    [Fact]
    public void AnAnchorCanRaiseOrLowerAnArmysStrengthAndMoraleWhichStayWithinBounds()
    {
        var run = Run.Start(
            LoadWith(
                [Army("riders", "west", "ashford", strength: 600, morale: 90), Army("raiders", "east", "coldwell", strength: 300, morale: 10)],
                EffectScenario.Anchor(
                    "omen",
                    """
                    { "kind": "adjustArmy", "army": "riders", "strengthBy": -200, "moraleBy": 20 },
                    { "kind": "adjustArmy", "army": "raiders", "strengthBy": -500, "moraleBy": -30 },
                    { "kind": "adjustArmy", "army": "riders", "strengthBy": 50 }
                    """)),
            seed: 1);

        run.SimulateTick();

        Assert.Equal([("riders", 450, 100.0), ("raiders", 0, 0.0)], run.Armies.Select(a => (a.Id, a.Strength, a.Morale)));
        Assert.Equal(
            [
                "23 September 3018: omen fires. [west, east]",
                "23 September 3018: The riders take Ashford for The West. [west]",
                "23 September 3018: The raiders take Coldwell for The East. [east]",
            ],
            run.Chronicle.Entries.Skip(1).Select(Known));
    }

    [Fact]
    public void AnAnchorCanRewriteAnArmysGoalsSoThatFromTheNextDayItMarchesByThem()
    {
        // The raiders hold Coldwell until the summons fires at the end of the first day; then they make for Brookend, a
        // day away, and hold it.
        var run = Run.Start(
            LoadWith(
                [Army("raiders", "east", "coldwell", strength: 500).Replace(
                    "\"goals\": []", "\"goals\": [ { \"kind\": \"holdPlace\", \"place\": \"coldwell\", \"weight\": 1 } ]", StringComparison.Ordinal)],
                EffectScenario.Anchor(
                    "summons",
                    """{ "kind": "rewriteArmyGoals", "army": "raiders", "goals": [ { "kind": "capturePlace", "place": "brookend", "weight": 2 } ] }""")),
            seed: 1);

        run.SimulateTick();

        var raiders = Assert.Single(run.Armies);
        Assert.Equal((Position)new AtPlace("coldwell"), raiders.Position);
        Assert.Equal([new CapturePlaceGoal("brookend", 2)], raiders.Goals);
        Assert.Equal(
            [
                "23 September 3018: summons fires. [east]",
                "23 September 3018: The raiders take Coldwell for The East. [east]",
            ],
            run.Chronicle.Entries.Skip(1).Select(Known));

        run.SimulateTick();
        run.SimulateTick();

        Assert.Equal((Position)new AtPlace("brookend"), Assert.Single(run.Armies).Position);
        Assert.Equal("east", run.OwnerOf("brookend"));
        Assert.Empty(run.SkippedEffects);
    }

    [Fact]
    public void RewritingTheGoalsOfAnArmyThatIsNotInTheRunIsSkippedAndNoted()
    {
        var run = Run.Start(
            LoadWith(
                [Army("riders", "west", "ashford"), Army("raiders", "east", "coldwell")],
                EffectScenario.Anchor(
                    "omen",
                    """
                    { "kind": "removeArmy", "army": "raiders" },
                    { "kind": "rewriteArmyGoals", "army": "raiders", "goals": [ { "kind": "reachPlace", "place": "ashford", "weight": 1 } ] },
                    { "kind": "rewriteArmyGoals", "army": "riders", "goals": [] }
                    """)),
            seed: 1);

        run.SimulateTick();

        Assert.Equal([(0, "omen", "raiders")], run.SkippedEffects.Select(s => (s.Tick, s.Anchor, s.Subject)));
        Assert.Empty(Assert.Single(run.Armies).Goals);
        Assert.Equal(
            [
                "23 September 3018: omen fires. [west, east]",
                "23 September 3018: The raiders are gone from the war. [west, east]",
                "23 September 3018: the omen passes The raiders by. [west, east]",
                "23 September 3018: The riders take Ashford for The West. [west]",
            ],
            run.Chronicle.Entries.Skip(1).Select(Known));
    }

    [Theory]
    [InlineData("\"army\": \"raiders\", \"goals\"", "\"army\": \"nobody\", \"goals\"", "anchors[0].effects[0].army", "names 'nobody', which is not one of the scenario's armies")]
    [InlineData("\"place\": \"brookend\"", "\"place\": \"nowhere\"", "anchors[0].effects[0].goals[0].place", "'nowhere', which is not a place on the map")]
    [InlineData("\"weight\": 2", "\"weight\": 0", "anchors[0].effects[0].goals[0].weight", "must be more than 0, but is 0")]
    [InlineData("\"capturePlace\", \"place\": \"brookend\"", "\"capturePlace\", \"place\": \"coldwell\"", "anchors[0].effects[0].goals[0].place", "'coldwell', which the army's own side owns already")]
    [InlineData("{ \"kind\": \"capturePlace\", \"place\": \"brookend\", \"weight\": 2 }", "{ \"kind\": \"hunt\", \"character\": \"scout\", \"staleAfter\": 2, \"searchWidening\": 1, \"weight\": 2 }", "anchors[0].effects[0].goals[0]", "has a kind an army cannot strive for yet")]
    [InlineData(", \"goals\": [ { \"kind\": \"capturePlace\", \"place\": \"brookend\", \"weight\": 2 } ]", "", "RewriteArmyGoalsData", "'goals'")]
    public void BadArmyGoalRewritesFailToLoadNamingTheField(string valid, string invalid, string expectedLocation, string expectedReason)
    {
        string json = TestScenario.WithAnchors(
            WithEffectTemplates(Json(
                armies: [Army("raiders", "east", "coldwell")],
                places: [Place("coldwell", "east")],
                scouts: new Scouts("west", "ashford"))),
            EffectScenario.Anchor(
                "summons",
                """{ "kind": "rewriteArmyGoals", "army": "raiders", "goals": [ { "kind": "capturePlace", "place": "brookend", "weight": 2 } ] }"""));
        Assert.Contains(valid, json, StringComparison.Ordinal);
        _ = Load(json);

        var e = Assert.Throws<ScenarioException>(() => Load(json.Replace(valid, invalid, StringComparison.Ordinal)));

        Assert.Contains("scenario.json", e.Message, StringComparison.Ordinal);
        Assert.Contains(expectedLocation, e.Message, StringComparison.Ordinal);
        Assert.Contains(expectedReason, e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AnArmyAnAnchorAddsCanHaveItsGoalsRewrittenByALaterAnchor()
    {
        var scenario = LoadWith(
            [],
            EffectScenario.Anchor("muster", $$"""{ "kind": "addArmy", "army": {{Army("reserve", "west", "ashford")}} }"""),
            EffectScenario.Anchor(
                "orders",
                """{ "kind": "rewriteArmyGoals", "army": "reserve", "goals": [ { "kind": "protectPlace", "place": "brookend", "weight": 1 } ] }""",
                preconditions: """{ "kind": "fired", "anchor": "muster" }"""));

        var run = Run.Start(scenario, seed: 1);
        run.SimulateTick();

        Assert.Equal([new ProtectPlaceGoal("brookend", 1)], Assert.Single(run.Armies).Goals);
    }

    [Fact]
    public void AnEffectOnAnArmyThatIsNotInTheRunIsSkippedAndNotedWhileTheOtherEffectsApply()
    {
        // The omen fires first, before the muster adds the reserve, and removes the raiders before it tries again.
        var run = Run.Start(
            LoadWith(
                [Army("riders", "west", "ashford", morale: 80), Army("raiders", "east", "coldwell")],
                EffectScenario.Anchor(
                    "omen",
                    """
                    { "kind": "removeArmy", "army": "raiders" },
                    { "kind": "removeArmy", "army": "raiders" },
                    { "kind": "adjustArmy", "army": "reserve", "moraleBy": 10 },
                    { "kind": "adjustArmy", "army": "riders", "moraleBy": -10 }
                    """),
                EffectScenario.Anchor(
                    "muster",
                    $$"""{ "kind": "addArmy", "army": {{Army("reserve", "west", "ashford")}} }""",
                    preconditions: """{ "kind": "fired", "anchor": "omen" }""")),
            seed: 1);

        run.SimulateTick();

        Assert.Equal([("riders", 70.0), ("reserve", 80.0)], run.Armies.Select(a => (a.Id, a.Morale)));
        Assert.Equal([(0, "omen", "raiders"), (0, "omen", "reserve")], run.SkippedEffects.Select(s => (s.Tick, s.Anchor, s.Subject)));
        Assert.Equal(
            [
                "23 September 3018: omen fires. [west, east]",
                "23 September 3018: The raiders are gone from the war. [west, east]",
                "23 September 3018: the omen passes The raiders by. [west, east]",
                "23 September 3018: the omen passes The reserve by. [west, east]",
                "23 September 3018: muster fires. [west]",
                "23 September 3018: The reserve appear at Ashford. [west]",
                "23 September 3018: The riders take Ashford for The West. [west]",
            ],
            run.Chronicle.Entries.Skip(1).Select(Known));
    }

    [Theory]
    [InlineData("\"faction\": \"west\", \"strength\": 400", "\"faction\": \"north\", \"strength\": 400", "anchors[0].effects[0].army.faction", "'north', which is not one of the scenario's factions")]
    [InlineData("\"strength\": 400", "\"strength\": -1", "anchors[0].effects[0].army.strength", "must be 0 or more, but is -1")]
    [InlineData("\"morale\": 60", "\"morale\": 120", "anchors[0].effects[0].army.morale", "must be from 0 to 100, but is 120")]
    [InlineData("\"at\": \"brookend\"", "\"at\": \"nowhere\"", "anchors[0].effects[0].army.at", "'nowhere', which is not a place on the map")]
    [InlineData("\"id\": \"reserve\"", "\"id\": \"riders\"", "anchors[0].effects[0].army.id", "must be present and unique, but is 'riders'")]
    [InlineData("\"army\": \"raiders\" }", "\"army\": \"nobody\" }", "anchors[0].effects[1].army", "names 'nobody', which is not one of the scenario's armies")]
    [InlineData("\"army\": \"riders\", \"strengthBy\"", "\"army\": \"nobody\", \"strengthBy\"", "anchors[0].effects[2].army", "names 'nobody', which is not one of the scenario's armies")]
    [InlineData("\"strengthBy\": -100", "\"strengthBy\": 0", "anchors[0].effects[2].strengthBy", "must be a whole number other than 0, but is 0")]
    [InlineData("\"moraleBy\": 5", "\"moraleBy\": 0", "anchors[0].effects[2].moraleBy", "must be a number other than 0, but is 0")]
    [InlineData(", \"strengthBy\": -100, \"moraleBy\": 5", "", "anchors[0].effects[2]", "needs a \"strengthBy\", a \"moraleBy\" or both")]
    [InlineData("\"armyAppears\": \"{date}: {army} appear at {place}.\",", "", "templates.armyAppears", "is needed, because of anchors[0].effects[0]")]
    [InlineData("\"armyRemoved\": \"{date}: {army} are gone from the war.\",", "", "templates.armyRemoved", "is needed, because of anchors[0].effects[1]")]
    [InlineData("\"armyAppears\": \"{date}: {army} appear at {place}.\"", "\"armyAppears\": \"{date}: {army} appear at {to}.\"", "templates.armyAppears", "{to}")]
    public void BadArmyEffectDataFailsToLoadNamingTheField(string valid, string invalid, string expectedLocation, string expectedReason)
    {
        string json = TestScenario.WithAnchors(
            WithEffectTemplates(Json(armies: [Army("riders", "west", "ashford"), Army("raiders", "east", "coldwell")])),
            EffectScenario.Anchor(
                "muster",
                $$"""
                { "kind": "addArmy", "army": {{Army("reserve", "west", "brookend", strength: 400, morale: 60)}} },
                { "kind": "removeArmy", "army": "raiders" },
                { "kind": "adjustArmy", "army": "riders", "strengthBy": -100, "moraleBy": 5 }
                """));
        Assert.Contains(valid, json, StringComparison.Ordinal);

        var e = Assert.Throws<ScenarioException>(() => Load(json.Replace(valid, invalid, StringComparison.Ordinal)));

        Assert.Contains("scenario.json", e.Message, StringComparison.Ordinal);
        Assert.Contains(expectedLocation, e.Message, StringComparison.Ordinal);
        Assert.Contains(expectedReason, e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void TwoAnchorsCannotAddArmiesWithTheSameId()
    {
        string reserve = $$"""{ "kind": "addArmy", "army": {{Army("reserve", "west", "brookend")}} }""";

        var e = Assert.Throws<ScenarioException>(
            () => LoadWith([], EffectScenario.Anchor("muster", reserve), EffectScenario.Anchor("rally", reserve)));

        Assert.Contains("anchors[1].effects[0].army.id must be present and unique, but is 'reserve'", e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AnArmyAnAnchorAddsNeedsTheTemplatesEveryArmyNeeds()
    {
        string json = TestScenario.WithAnchors(
                WithEffectTemplates(Json()),
                EffectScenario.Anchor("muster", $$"""{ "kind": "addArmy", "army": {{Army("reserve", "west", "brookend")}} }"""))
            .Replace("\"armyDeparture\": \"{date}: {army} march from {from} for {to}.\",", "", StringComparison.Ordinal);

        var e = Assert.Throws<ScenarioException>(() => Load(json));

        Assert.Contains("templates.armyDeparture is needed", e.Message, StringComparison.Ordinal);
    }

    /// <summary>
    /// Loads an <see cref="ArmyScenario"/> fielding <paramref name="armies"/>, with <paramref name="anchors"/> and the
    /// templates army effects need.
    /// </summary>
    private static Scenario LoadWith(string[] armies, params string[] anchors) =>
        Load(TestScenario.WithAnchors(WithEffectTemplates(Json(armies: armies)), anchors));

    private static string WithEffectTemplates(string json) =>
        json.Replace(
            "\"start\": \"{date}: the run starts.\",",
            """
            "start": "{date}: the run starts.",
                "armyAppears": "{date}: {army} appear at {place}.",
                "armyRemoved": "{date}: {army} are gone from the war.",
                "effectSkipped": "{date}: {anchor} passes {subject} by.",
            """,
            StringComparison.Ordinal);

    private static string Known(Core.Chronicles.ChronicleEntry entry) => $"{entry.Text} [{string.Join(", ", entry.KnownTo)}]";
}
