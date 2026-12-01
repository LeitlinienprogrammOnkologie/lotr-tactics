using LotrTactics.Core.Anchors;
using LotrTactics.Core.Placements;
using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Runs;
using LotrTactics.Tests.Scenarios;
using static LotrTactics.Tests.Armies.ArmyScenario;

namespace LotrTactics.Tests.Armies;

/// <summary>
/// Anchors can depend on the war (design §4, spec "Anchors"): on a battle being fought at a place, on a place being
/// owned by a faction or a side, and on an army being at a place. Like any precondition, each is checked when the anchor
/// is considered, at the end of the day, after the day's battles and before the day's captures. The scenarios are
/// <see cref="ArmyScenario"/>s whose anchors (<see cref="EffectScenario.Anchor"/>) have no effects.
/// </summary>
public class ArmyAnchorPreconditionTests
{
    [Fact]
    public void AnAnchorOnABattleAtAPlaceRollsOnTheFirstDayABattleIsFoughtThere()
    {
        // The guard reach Brookend, a day and a half from Ashford, on the second day, and join battle with the raiders,
        // who are as strong, so the battle goes on for days.
        var run = Run.Start(
            LoadWith(
                [Army("guard", "west", "ashford", goes: "brookend"), Army("raiders", "east", "brookend")],
                BattleSection(casualtyRate: 0.05),
                Anchor("siege", """{ "kind": "battleAt", "place": "brookend" }""")),
            seed: 1);

        run.SimulateTick();
        Assert.Empty(run.AnchorRolls);

        run.SimulateTicks(3);
        Assert.Equal([new AnchorRoll("siege", 1, 1, Fired: true)], run.AnchorRolls);
    }

    [Fact]
    public void AnAnchorOnABattleAtAPlaceRollsEvenIfTheBattleThereIsWonInItsFirstRound()
    {
        // Without noise, at a casualty rate of 0.5, the guard (1000) destroy the raiders (300) at Brookend in the first
        // round, so the battle there begins and ends on the first day.
        var run = Run.Start(
            LoadWith(
                [Army("guard", "west", "brookend", strength: 1000, morale: 100), Army("raiders", "east", "brookend", strength: 300, morale: 100)],
                BattleSection(casualtyRate: 0.5, noise: 0),
                Anchor("victory", """{ "kind": "battleAt", "place": "brookend" }""")),
            seed: 1);

        run.SimulateTick();

        Assert.Equal(["guard"], run.Armies.Select(a => a.Id));
        Assert.Equal([new AnchorRoll("victory", 0, 1, Fired: true)], run.AnchorRolls);
    }

    [Fact]
    public void AnAnchorOnABattleAtAPlaceNeverRollsIfNoBattleIsFoughtThere()
    {
        // A battle is fought at Coldwell, but none at Brookend, where only the raiders stand.
        var run = Run.Complete(
            LoadWith(
                [Army("raiders", "east", "brookend"), Army("guard", "west", "coldwell"), Army("raiders2", "east", "coldwell")],
                BattleSection(casualtyRate: 0.05),
                Anchor("siege", """{ "kind": "battleAt", "place": "brookend" }""")),
            seed: 1);

        Assert.Equal("deadline", run.EndedBy);
        Assert.Contains(run.Chronicle.Entries, e => e.Text.Contains("battle is joined at Coldwell", StringComparison.Ordinal));
        Assert.Empty(run.AnchorRolls);
    }

    [Fact]
    public void AnAnchorOnAPlacesOwnerRollsOnTheFirstDayIfThePlaceIsOwnedSoFromTheStart()
    {
        var run = Run.Start(
            LoadWith(
                [Army("raiders", "east", "coldwell")],
                places: [Place("brookend", owner: "west")],
                Anchor("held", """{ "kind": "placeOwned", "place": "brookend", "faction": "west" }""")),
            seed: 1);

        run.SimulateTick();

        Assert.Equal([new AnchorRoll("held", 0, 1, Fired: true)], run.AnchorRolls);
    }

    [Fact]
    public void AnAnchorOnAPlacesOwnerRollsTheDayAfterACaptureGivesThePlaceToTheFactionOrSideItNames()
    {
        // The raiders take Brookend from the west at the end of the first day, after the anchors have rolled. Coldwell,
        // which no one owns, is owned by no side.
        var run = Run.Start(
            LoadWith(
                [Army("raiders", "east", "brookend")],
                places: [Place("brookend", owner: "west")],
                Anchor("fallen", """{ "kind": "placeOwned", "place": "brookend", "faction": "east" }"""),
                Anchor("dark", """{ "kind": "placeOwned", "place": "brookend", "side": "evil" }"""),
                Anchor("free", """{ "kind": "placeOwned", "place": "brookend", "side": "good" }"""),
                Anchor("wild", """{ "kind": "placeOwned", "place": "coldwell", "side": "neutral" }""")),
            seed: 1);

        run.SimulateTicks(3);

        Assert.Equal(
            [new AnchorRoll("free", 0, 1, Fired: true), new AnchorRoll("fallen", 1, 1, Fired: true), new AnchorRoll("dark", 1, 1, Fired: true)],
            run.AnchorRolls);
    }

    [Fact]
    public void AnAnchorOnAnArmyAtAPlaceRollsOnceTheArmyHasMarchedThere()
    {
        // The riders reach Brookend, a day and a half from Ashford, on the second day. An army an anchor adds counts too,
        // from the day it appears.
        var run = Run.Start(
            LoadWith(
                [Army("riders", "west", "ashford", goes: "brookend")],
                battles: null,
                Anchor("arrival", """{ "kind": "armyAt", "army": "riders", "place": "brookend" }"""),
                EffectScenario.Anchor(
                    "muster",
                    $$"""{ "kind": "addArmy", "army": {{Army("reserve", "west", "coldwell")}} }""",
                    """{ "kind": "dateWindow", "from": "25 September 3018" }"""),
                Anchor("mustered", """{ "kind": "armyAt", "army": "reserve", "place": "coldwell" }""")),
            seed: 1);

        run.SimulateTick();
        Assert.Empty(run.AnchorRolls);

        run.SimulateTicks(3);
        Assert.Equal(
            [new AnchorRoll("arrival", 1, 1, Fired: true), new AnchorRoll("muster", 2, 1, Fired: true), new AnchorRoll("mustered", 2, 1, Fired: true)],
            run.AnchorRolls);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(55, 55)]
    public void AnAnchorOnAnArmyAtAPlaceNeverRollsIfTheArmyIsDestroyedOrRoutsFirst(double breakThreshold, double routThreshold)
    {
        // Without noise, at a casualty rate of 0.2, the guard (1000, at full morale) inflict 200 losses on the raiders
        // (300, at morale 60) in the first round, which takes all their morale. With no thresholds they fight on and are
        // destroyed in the second round; with a break and rout threshold of 55 they rout after the first. The anchor
        // waits for the second day.
        var run = Run.Complete(
            LoadWith(
                [Army("guard", "west", "brookend", strength: 1000, morale: 100), Army("raiders", "east", "brookend", strength: 300, morale: 60)],
                BattleSection(casualtyRate: 0.2, noise: 0, breakThreshold: breakThreshold, routThreshold: routThreshold),
                Anchor(
                    "stand",
                    """
                    { "kind": "armyAt", "army": "raiders", "place": "brookend" },
                    { "kind": "dateWindow", "from": "24 September 3018" }
                    """)),
            seed: 1);

        Assert.Equal("deadline", run.EndedBy);
        Assert.DoesNotContain(run.Armies, a => a.Id == "raiders");
        Assert.Empty(run.AnchorRolls);
    }

    [Fact]
    public void FatesPlacementsShiftTheProbabilityOfAnAnchorOnTheWarWhenItRolls()
    {
        // The battle at Brookend begins on the first day, so both anchors roll then: the rescue, at no chance of its own,
        // raised to a certainty, and the ruin, a certainty lowered to no chance.
        string json = Json(
            armies: [Army("guard", "west", "brookend"), Army("raiders", "east", "brookend")],
            places: [Place("brookend", owner: "west")],
            battles: BattleSection(casualtyRate: 0.05));
        json = json.Replace("\"endConditions\": [", "\"fate\": { \"budget\": 20, \"costPer10Points\": 1 },\n  \"endConditions\": [", StringComparison.Ordinal);
        var scenario = Load(TestScenario.WithAnchors(
            json,
            Anchor("rescue", """{ "kind": "battleAt", "place": "brookend" }""").Replace("\"probability\": 1", "\"probability\": 0", StringComparison.Ordinal),
            Anchor(
                "ruin",
                """
                { "kind": "placeOwned", "place": "brookend", "side": "good" },
                { "kind": "armyAt", "army": "raiders", "place": "brookend" }
                """)));
        var run = Run.Start(scenario, seed: 1, [new Placement("rescue", +100, Tick: 0), new Placement("ruin", -100, Tick: 0)]);

        run.SimulateTick();

        Assert.Equal([new AnchorRoll("rescue", 0, 1, Fired: true), new AnchorRoll("ruin", 0, 0, Fired: false)], run.AnchorRolls);
        Assert.All(run.Fate.Placements, p => Assert.Equal((PlacementState.Spent, (int?)0), (p.State, p.SettledOn)));
    }

    private static string Anchor(string id, string preconditions) => EffectScenario.Anchor(id, "", preconditions);

    /// <summary>
    /// Loads an <see cref="ArmyScenario"/> fielding <paramref name="armies"/>, with the <paramref name="battles"/>
    /// section, if any, and <paramref name="anchors"/>.
    /// </summary>
    private static Scenario LoadWith(string[] armies, string? battles, params string[] anchors) =>
        Load(TestScenario.WithAnchors(WithEffectTemplates(Json(armies: armies, battles: battles)), anchors));

    /// <summary>
    /// Loads an <see cref="ArmyScenario"/> fielding <paramref name="armies"/>, with <paramref name="places"/> and
    /// <paramref name="anchors"/>.
    /// </summary>
    private static Scenario LoadWith(string[] armies, string[] places, params string[] anchors) =>
        Load(TestScenario.WithAnchors(WithEffectTemplates(Json(armies: armies, places: places)), anchors));

    private static string WithEffectTemplates(string json) =>
        json.Replace(
            "\"start\": \"{date}: the run starts.\",",
            """
            "start": "{date}: the run starts.",
                "armyAppears": "{date}: {army} appear at {place}.",
                "effectSkipped": "{date}: {anchor} passes {subject} by.",
            """,
            StringComparison.Ordinal);
}
