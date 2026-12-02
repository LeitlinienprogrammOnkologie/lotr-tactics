using LotrTactics.Core.Factions;
using LotrTactics.Core.Runs;
using LotrTactics.Tests.Runs;
using static LotrTactics.Tests.Sway.SwayScenario;
using static LotrTactics.Tests.Sway.ThreeSideScenario;

namespace LotrTactics.Tests.Sway;

/// <summary>
/// With more than two sides, a faction holds a disposition toward each, and its side follows them (spec "Dispositions
/// toward each side", ADR-0009): it joins the side it favours most at +60 or more, ties going to the side declared
/// first; on a side, it moves to another only when that one reaches +60 and is higher than its own; it falls back to
/// neutral when its own comes inside +30. A move toward a side raises the disposition toward it and lowers it by as much
/// toward every side hostile to it, and a move away does the reverse. The scenarios are <see cref="ThreeSideScenario"/>s:
/// the sun and the moon allied, the storm hostile to both.
/// </summary>
public class ThreeSideDispositionTests
{
    [Theory]
    [InlineData("""{ "sun": 80 }""", SunId)]
    [InlineData("""{ "sun": 70, "moon": 75 }""", MoonId)]
    [InlineData("""{ "sun": 60, "moon": 60 }""", SunId)]
    [InlineData("""{ "moon": 60, "storm": 60 }""", MoonId)]
    [InlineData("""{ "storm": 60, "sun": 59 }""", StormId)]
    [InlineData("""{ "sun": 59, "moon": 59, "storm": 59 }""", Side.NeutralId)]
    [InlineData("{}", Side.NeutralId)]
    public void AFactionStartsOnTheSideItFavoursMostAtSixtyOrMoreWithTiesToTheSideDeclaredFirst(string dispositions, string side)
    {
        var run = Run.Start(Load(Json(woodfolk: dispositions)), seed: 1);

        Assert.Equal(run.Scenario.Sides.Named(side), run.SideOfFaction(Woodfolk));
    }

    [Fact]
    public void AMoveTowardASideRaisesItAndLowersEverySideHostileToItLeavingItsAlliesAlone()
    {
        var run = Run.Start(
            Load(Json(woodfolk: """{ "sun": 10, "moon": 20, "storm": 30 }"""), Anchor("stirring", $"{ShiftToward(Woodfolk, MoonId, 15)}, {ShiftAwayFrom(Woodfolk, SunId, 5)}")),
            seed: 1);

        run.SimulateTick();

        Assert.Equal((5, 35, 20), Leaning(run, Woodfolk));
    }

    [Fact]
    public void AMoveTowardTheSideHostileToTheRestMovesEveryOtherSideAway()
    {
        var run = Run.Start(Load(Json(woodfolk: """{ "sun": 10, "moon": 20 }"""), Anchor("darkening", ShiftToward(Woodfolk, StormId, 25))), seed: 1);

        run.SimulateTick();

        Assert.Equal((-15, -5, 25), Leaning(run, Woodfolk));
    }

    [Fact]
    public void EachDispositionStaysBetweenMinusAndPlusAHundred()
    {
        var run = Run.Start(Load(Json(woodfolk: """{ "sun": 90, "storm": -95 }"""), Anchor("rallying", $"{ShiftToward(Woodfolk, SunId, 30)}, {ShiftAwayFrom(Woodfolk, SunId, 50)}")), seed: 1);

        run.SimulateTick();

        Assert.Equal((50, 0, -50), Leaning(run, Woodfolk));
    }

    [Theory]
    [InlineData(10, SunId, new string[0])]
    [InlineData(20, SunId, new string[0])]
    [InlineData(21, MoonId, new[] { MoonId })]
    public void AFactionOnASideMovesToAnotherOnlyWhenItReachesSixtyAndIsHigherThanItsOwn(int by, string side, string[] joined)
    {
        // The west start on the sun at +70, leaning +50 toward the moon, its ally, so a move toward the moon leaves its
        // disposition toward the sun as it is.
        var run = Run.Start(Load(Json(west: """{ "sun": 70, "moon": 50 }"""), Anchor("courting", ShiftToward(West, MoonId, by))), seed: 1);

        run.SimulateTick();

        Assert.Equal((70, 50 + by), (run.DispositionOf(West, Sun), run.DispositionOf(West, Moon)));
        Assert.Equal(run.Scenario.Sides.Named(side), run.SideOfFaction(West));
        Assert.Equal(joined, run.SideChanges.Select(c => c.To.Id));
    }

    [Fact]
    public void AFactionThatFallsInsideThirtyTowardItsSideGoesNeutralAndJoinsTheSideItReachesSixtyTowardWithThatSidesEntry()
    {
        // Away from the sun by 41: the sun to +29, inside +30, and the storm, hostile to the sun, up to +41. Then toward
        // the storm by 20: the storm to +61, the sun to +9 and the moon to -20.
        var run = Run.Start(
            Load(Json(west: """{ "sun": 70 }"""), Anchor("doubting", ShiftAwayFrom(West, SunId, 41)), Anchor("turning", ShiftToward(West, StormId, 20), day: 24)),
            seed: 1);

        run.SimulateTicks(2);

        Assert.Equal((9, -20, 61), Leaning(run, West));
        Assert.Equal([(Sun, Side.Neutral), (Side.Neutral, Storm)], run.SideChanges.Select(c => (c.From, c.To)));
        Assert.Equal(
            ["23 September 3018: The West fall back to neutral.", "24 September 3018: The West join the Storm."],
            run.Chronicle.Entries.Where(e => e.Kind is "fallsBackToNeutral" or "joins:storm").Select(e => e.Text));
    }

    [Fact]
    public void HarmByOneAllyMovesAFactionTowardTheSideHostileToItAndLeavesItsDispositionTowardTheOtherAllyAlone()
    {
        // The woodfolk are on the moon, and the west's army, of the sun, stands at Brookend, which they care about: a side
        // they aren't on, so it harms them, ally or not.
        var run = Run.Start(
            Load(WithSway(
                Json(woodfolk: """{ "moon": 70 }""", cares: [(Woodfolk, ["brookend"])], armies: [Armies.ArmyScenario.Army("host", West, "brookend")]),
                "\"harmShift\": 10")),
            seed: 1);

        run.SimulateTick();

        Assert.Equal((-10, 70, 10), Leaning(run, Woodfolk));
        Assert.Equal(Moon, run.SideOfFaction(Woodfolk));
    }

    [Fact]
    public void AMoveThatTakesTwoSidesToSixtyAtOnceJoinsTheSideDeclaredFirst()
    {
        // The east's army, of the storm, harms the neutral woodfolk at Brookend: a move away from the storm, which raises
        // both the sun and the moon, hostile to it, from +50 to +60 at once.
        var run = Run.Start(
            Load(WithSway(
                Json(woodfolk: """{ "sun": 50, "moon": 50 }""", cares: [(Woodfolk, ["brookend"])], armies: [Armies.ArmyScenario.Army("horde", East, "brookend")]),
                "\"harmShift\": 10")),
            seed: 1);

        run.SimulateTick();

        Assert.Equal((60, 60, -10), Leaning(run, Woodfolk));
        Assert.Equal(Sun, run.SideOfFaction(Woodfolk));
    }

    [Fact]
    public void HarmFromSeveralSidesIsAddedUpSideBySideAndClampedOnce()
    {
        // The storm's army at Dunmere and the sun's at Brookend both harm the neutral woodfolk. Away from the storm: the
        // sun +10, the moon +10, the storm -10. Away from the sun: the sun -10, the storm +10. Together only the moon moves,
        // where clamping after each would have left the sun and the storm at 90 and -90.
        var run = Run.Start(
            Load(WithSway(
                Json(
                    woodfolk: """{ "sun": 100, "storm": -100 }""",
                    cares: [(Woodfolk, ["dunmere", "brookend"])],
                    armies: [Armies.ArmyScenario.Army("host", West, "brookend"), Armies.ArmyScenario.Army("horde", East, "dunmere")]),
                "\"harmShift\": 10")),
            seed: 1);

        run.SimulateTick();

        Assert.Equal((100, 10, -100), Leaning(run, Woodfolk));
    }

    [Fact]
    public void AFixedFactionsDispositionsNeverMove()
    {
        var scenario = Load(Json(woodfolk: """{ "moon": 40 }""", fixedFactions: [Woodfolk]), Anchor("courting", ShiftToward(Woodfolk, StormId, 30)));

        var run = Run.Start(scenario, seed: 1);
        run.SimulateTick();

        Assert.Equal((0, 40, 0), Leaning(run, Woodfolk));
        Assert.Equal(Side.Neutral, run.SideOfFaction(Woodfolk));
        Assert.Empty(run.SideChanges);
    }

    [Fact]
    public void ALeadersPullBringsAFactionBackAcrossFromAHostileSideStraightToTheSideItStartedOn()
    {
        // The west start on the sun at +70. An anchor drives them toward the storm by 100 on the first day: the storm
        // +100, the sun -30 and the moon -100, so they join the storm. The warden pulls them back toward the sun by 30 a
        // day from that evening, which leaves the moon, the sun's ally, alone: the sun 0 and the storm +70, then +30 and
        // +40, then +60 and +10, where the sun is higher than the storm and they go straight back to it.
        var run = Run.Start(
            Load(WithSway(Led(Json(west: """{ "sun": 70 }"""), West), "\"leaderPull\": 30"), Anchor("seduced", ShiftToward(West, StormId, 100))),
            seed: 1);

        run.SimulateTick();
        Assert.Equal(((0, -100, 70), Storm), (Leaning(run, West), run.SideOfFaction(West)));

        run.SimulateTicks(2);
        Assert.Equal(((60, -100, 10), Sun), (Leaning(run, West), run.SideOfFaction(West)));
        Assert.Equal([new SideChange(0, West, Sun, Storm), new SideChange(2, West, Storm, Sun)], run.SideChanges);
    }
}
