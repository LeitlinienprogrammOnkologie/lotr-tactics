using LotrTactics.Core.Factions;
using LotrTactics.Core.Maps;
using LotrTactics.Core.Runs;
using LotrTactics.Tests.Armies;
using LotrTactics.Tests.Runs;
using static LotrTactics.Tests.Sway.SideChangeScenario;
using Person = LotrTactics.Tests.Armies.LeaderScenario.Person;
using LotrTactics.Tests.Scenarios;

namespace LotrTactics.Tests.Sway;

/// <summary>
/// What a change of side does to armies (spec "What a change of side does"): an army becomes hostile, or stops being
/// hostile, to the other side's armies from the moment its faction's side changes, in battles, detection and captures.
/// The scenarios are <see cref="SideChangeScenario"/>s, whose shifts come at the end of the day.
/// </summary>
public class SideChangeArmyTests
{
    [Fact]
    public void ABattleEndsWhenOneSidesLastArmyThereStopsBeingHostileWithTheUsualBattleEndsEntry()
    {
        // Without noise, at a casualty rate of 0.1 and with no morale lost, each side loses a tenth of the other's strength a
        // round: 100 on the first day and 90 on the second, when the east falls back to neutral and the battle ends.
        var run = Run.Start(
            Load(
                Json(
                    armies: [ArmyScenario.Army("guard", "west", "brookend", morale: 100), ArmyScenario.Army("raiders", "east", "brookend", morale: 100)],
                    battles: ArmyScenario.BattleSection(casualtyRate: 0.1, noise: 0, moraleLoss: 0)),
                SwayScenario.Anchor("parley", SwayScenario.Shift("east", +71), day: 24)),
            seed: 1);

        run.SimulateTicks(3);

        Assert.Equal(Side.Neutral, run.SideOfFaction("east"));
        Assert.Equal([("guard", 810), ("raiders", 810)], run.Armies.Select(a => (a.Id, a.Strength)));
        Assert.Equal(
            [
                "23 September 3018: the run starts. [west, east, hillfolk]",
                "23 September 3018: battle is joined at Brookend. [west, east]",
                "24 September 3018: parley fires. [east]",
                "24 September 3018: The East fall back to neutral. [west, east, hillfolk]",
                "24 September 3018: the battle at Brookend ends after 2 days; the good side lost 190 and the evil side 190. [west, east]",
                "24 September 3018: The guard take Brookend for The West. [west]",
            ],
            KnownWithoutSightings(run));
    }

    [Fact]
    public void ANeutralArmyWhoseFactionJoinsASideSightsAndFightsTheOtherSidesArmiesFromTheNextDayAndItsFactionKeepsWhatItLearned()
    {
        var run = Run.Start(
            Load(
                Json(
                    armies: [ArmyScenario.Army("herders", "hillfolk", "brookend", morale: 100), ArmyScenario.Army("raiders", "east", "brookend", morale: 100)],
                    battles: ArmyScenario.BattleSection(casualtyRate: 0.1, noise: 0, moraleLoss: 0)),
                SwayScenario.Anchor("rising", SwayScenario.Shift("hillfolk", +60), day: 24),
                SwayScenario.Anchor("calming", SwayScenario.Shift("hillfolk", -31), day: 26)),
            seed: 1);

        run.SimulateTicks(2);
        Assert.Equal(TestSides.Good, run.SideOfFaction("hillfolk"));
        Assert.DoesNotContain(run.Chronicle.Entries, e => e.Text.Contains(" sight ", StringComparison.Ordinal) || e.Text.Contains("battle", StringComparison.Ordinal));
        Assert.Equal([1000, 1000], run.Armies.Select(a => a.Strength));

        run.SimulateTick();
        Assert.Equal(
            [
                "25 September 3018: The herders sight The raiders, 1000 strong, at Brookend. [hillfolk]",
                "25 September 3018: The raiders sight The herders, 1000 strong, at Brookend. [east]",
                "25 September 3018: battle is joined at Brookend. [east, hillfolk]",
            ],
            run.Chronicle.Entries.Where(e => e.Tick == 2).Select(Known));
        Assert.Equal([900, 900], run.Armies.Select(a => a.Strength));

        run.SimulateTick();
        Assert.Equal(Side.Neutral, run.SideOfFaction("hillfolk"));
        Assert.Contains(run.Chronicle.Entries, e => e.Text == "26 September 3018: the battle at Brookend ends after 2 days; the good side lost 190 and the evil side 190.");

        run.SimulateTick();
        Assert.DoesNotContain(run.Chronicle.Entries, e => e.Tick == 4 && e.Text.Contains(" sight ", StringComparison.Ordinal));
        Assert.Equal((900, 3), (run.BeliefsOf("hillfolk").Armies["raiders"].Strength, run.BeliefsOf("hillfolk").Armies["raiders"].Tick));
    }

    [Fact]
    public void ANeutralArmyWhoseFactionJoinsASideTakesThePlaceItStandsAtFromTheOtherSideThatDay()
    {
        var run = Run.Start(
            Load(
                Json(armies: [ArmyScenario.Army("herders", "hillfolk", "brookend")], places: [ArmyScenario.Place("brookend", owner: "east")]),
                SwayScenario.Anchor("rising", SwayScenario.Shift("hillfolk", +60), day: 24)),
            seed: 1);

        run.SimulateTicks(2);

        Assert.Equal([new Capture("brookend", "east", "hillfolk", "herders", 1)], run.Captures);
        Assert.Equal(
            [
                "24 September 3018: rising fires. [hillfolk]",
                "24 September 3018: The Hillfolk join the good side. [west, east, hillfolk]",
                "24 September 3018: The herders take Brookend for The Hillfolk. [east, hillfolk]",
            ],
            run.Chronicle.Entries.Where(e => e.Tick == 1).Select(Known));
    }

    [Fact]
    public void APlaceGoesWithItsOwnerSoTheOtherSideTakesItOnceItsOwnerJoinsASide()
    {
        var run = Run.Start(
            Load(
                Json(armies: [ArmyScenario.Army("raiders", "east", "brookend")], places: [ArmyScenario.Place("brookend", owner: "hillfolk")]),
                SwayScenario.Anchor("rising", SwayScenario.Shift("hillfolk", +60), day: 24)),
            seed: 1);

        run.SimulateTick();
        Assert.Empty(run.Captures);

        run.SimulateTick();
        Assert.Equal([new Capture("brookend", "hillfolk", "east", "raiders", 1)], run.Captures);
    }

    [Theory]
    [InlineData("east", +160)]
    [InlineData("west", -160)]
    public void ACaptureGoalOnAPlaceTheArmysOwnSideNowOwnsCountsAsHoldingIt(string faction, int by)
    {
        // The riders reach Coldwell, two and a half days away, on the third day. Coldwell's owner and the riders are on the
        // same side by then, so they hold it rather than take it.
        var run = Run.Complete(
            Load(
                Json(armies: [Capturing(ArmyScenario.Army("riders", "west", "ashford", goes: "coldwell"))], places: [ArmyScenario.Place("coldwell", owner: "east")]),
                SwayScenario.Anchor("turning", SwayScenario.Shift(faction, by), day: 23)),
            seed: 1);

        Assert.Equal(run.SideOfFaction("west"), run.SideOfFaction("east"));
        Assert.Equal(new AtPlace("coldwell"), run.Armies.Single().Position);
        Assert.Equal("east", run.OwnerOf("coldwell"));
        Assert.Empty(run.Captures);
    }

    [Fact]
    public void AnArmyWhoseLeadersFactionLeavesTheArmysSideLosesTheLeaderlessMoraleAndGoesOnWithoutALeader()
    {
        // The captain, of the hillfolk, who start on the good side, leads the west's guard until the hillfolk fall back to
        // neutral at the end of the second day.
        var run = Run.Start(
            Load(
                Json(
                    armies: [LeaderScenario.Led(ArmyScenario.Army("guard", "west", "ashford", morale: 70), "captain")],
                    people: [new Person("captain", "hillfolk", "ashford")],
                    battles: """{ "leaderlessMoraleLoss": 25 }""",
                    hillfolk: 80),
                SwayScenario.Anchor("parting", SwayScenario.Shift("hillfolk", -51), day: 24)),
            seed: 1);

        run.SimulateTick();
        Assert.Equal(("captain", 70.0), (run.Armies.Single().Leader, run.Armies.Single().Morale));

        run.SimulateTick();
        Assert.Equal((null, 45.0), (run.Armies.Single().Leader, run.Armies.Single().Morale));
        Assert.Equal(
            [
                "24 September 3018: parting fires. [hillfolk]",
                "24 September 3018: The Hillfolk fall back to neutral. [west, east, hillfolk]",
                "24 September 3018: The guard lose The captain and fight on without a leader. [west, hillfolk]",
            ],
            run.Chronicle.Entries.Where(e => e.Tick == 1).Select(Known));
    }

    [Fact]
    public void ALeaderWhoseFactionChangesSideTogetherWithTheArmysLeadsItStill()
    {
        var run = Run.Start(
            Load(
                Json(armies: [LeaderScenario.Led(ArmyScenario.Army("guard", "west", "ashford"), "marshal")], people: [new Person("marshal", "west", "ashford")]),
                SwayScenario.Anchor("turning", SwayScenario.Shift("west", -160), day: 23)),
            seed: 1);

        run.SimulateTicks(2);

        Assert.Equal(TestSides.Evil, run.SideOf("marshal"));
        Assert.Equal("marshal", run.Armies.Single().Leader);
        Assert.DoesNotContain(run.Chronicle.Entries, e => e.Text.Contains("without a leader", StringComparison.Ordinal));
    }
}
