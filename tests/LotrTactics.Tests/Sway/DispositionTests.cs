using LotrTactics.Core.Anchors;
using LotrTactics.Core.Factions;
using LotrTactics.Core.Runs;
using static LotrTactics.Tests.Sway.SwayScenario;

namespace LotrTactics.Tests.Sway;

/// <summary>
/// A run keeps each faction's disposition and side, starting from the scenario's (design §5, spec "Dispositions and
/// sides"). A faction joins a side when its disposition reaches +60 or -60, and falls back to neutral only when it comes
/// inside ±30. The scenarios are <see cref="SwayScenario"/>s.
/// </summary>
public class DispositionTests
{
    [Theory]
    [InlineData(80, Side.Good)]
    [InlineData(60, Side.Good)]
    [InlineData(59, Side.Neutral)]
    [InlineData(40, Side.Neutral)]
    [InlineData(-59, Side.Neutral)]
    [InlineData(-60, Side.Evil)]
    [InlineData(-100, Side.Evil)]
    public void AFactionStartsOnTheSideItsDispositionGivesAtSixtyAndNeutralOtherwise(int disposition, Side side)
    {
        var run = Run.Start(Load(Json(woodfolk: disposition)), seed: 1);

        Assert.Equal((disposition, side), (run.DispositionOf(Woodfolk), run.SideOfFaction(Woodfolk)));
        Assert.Equal((80, Side.Good), (run.DispositionOf(West), run.SideOfFaction(West)));
        Assert.Equal((-80, Side.Evil), (run.DispositionOf(East), run.SideOfFaction(East)));
    }

    [Fact]
    public void AShiftThatTakesANeutralFactionToSixtyJoinsItToThatSideWithAnEntryKnownToEveryFaction()
    {
        var run = Run.Start(Load(Json(woodfolk: 40), Anchor("rousing", Shift(Woodfolk, +20), day: 24)), seed: 1);

        run.SimulateTick();
        Assert.Equal((40, Side.Neutral), (run.DispositionOf(Woodfolk), run.SideOfFaction(Woodfolk)));

        run.SimulateTick();
        Assert.Equal((60, Side.Good), (run.DispositionOf(Woodfolk), run.SideOfFaction(Woodfolk)));
        Assert.Equal([new SideChange(1, Woodfolk, Side.Neutral, Side.Good)], run.SideChanges);
        var entry = run.Chronicle.Entries.Single(e => e.Text.Contains("join", StringComparison.Ordinal));
        Assert.Equal(("24 September 3018: The Woodfolk join the good side.", "joinsGood"), (entry.Text, entry.Kind));
        Assert.Equal([West, East, Woodfolk], entry.KnownTo);
        Assert.Equal("24 September 3018: rousing fires.", run.Chronicle.Entries[^2].Text);
    }

    [Fact]
    public void ASnapshotShowsEachFactionOnTheSideItIsOnNow()
    {
        var run = Run.Start(Load(Json(woodfolk: 40), Anchor("rousing", Shift(Woodfolk, +20))), seed: 1);
        Assert.Equal([Side.Good, Side.Evil, Side.Neutral], run.Snapshot().Factions.Select(f => f.Side));

        run.SimulateTick();

        Assert.Equal([Side.Good, Side.Evil, Side.Good], run.Snapshot().Factions.Select(f => f.Side));
    }

    [Fact]
    public void AnAnchorThatShiftsADispositionIsKnownToTheFactionItShifts()
    {
        var run = Run.Start(Load(Json(), Anchor("stirring", Shift(Woodfolk, +5)), Anchor("souring", Shift(East, -5))), seed: 1);

        run.SimulateTick();

        Assert.Equal(
            [("23 September 3018: stirring fires.", [Woodfolk]), ("23 September 3018: souring fires.", new[] { East })],
            run.Chronicle.Entries.Skip(1).Select(e => (e.Text, e.KnownTo.ToArray())));
    }

    [Theory]
    [InlineData(40, new[] { +19 }, 59, new Side[0])]
    [InlineData(40, new[] { +20, -30 }, 30, new[] { Side.Good })]
    [InlineData(40, new[] { +20, -31 }, 29, new[] { Side.Good, Side.Neutral })]
    [InlineData(40, new[] { -99 }, -59, new Side[0])]
    [InlineData(-40, new[] { -20, +30 }, -30, new[] { Side.Evil })]
    [InlineData(-40, new[] { -20, +31 }, -29, new[] { Side.Evil, Side.Neutral })]
    [InlineData(80, new[] { -140 }, -60, new[] { Side.Evil })]
    [InlineData(80, new[] { -120 }, -40, new[] { Side.Neutral })]
    [InlineData(-80, new[] { +150, -40 }, 30, new[] { Side.Good })]
    public void AFactionJoinsASideAtSixtyAndFallsBackToNeutralOnlyWhenItComesInsideThirty(int start, int[] shifts, int disposition, Side[] sides)
    {
        var run = Run.Start(Load(Json(woodfolk: start), Anchor("shifts", string.Join(", ", shifts.Select(by => Shift(Woodfolk, by))))), seed: 1);

        run.SimulateTick();

        Assert.Equal(disposition, run.DispositionOf(Woodfolk));
        Assert.Equal(sides, run.SideChanges.Select(c => c.To));
        Assert.Equal(sides.Prepend(Dispositions.SideOf(start)).SkipLast(1), run.SideChanges.Select(c => c.From));
        Assert.Equal(sides.Length == 0 ? Dispositions.SideOf(start) : sides[^1], run.SideOfFaction(Woodfolk));
    }

    [Fact]
    public void AShiftOnAFixedFactionIsSkippedAndNotedWhileTheAnchorsOtherEffectsStillApply()
    {
        var scenario = Load(Json(woodfolk: 40, fixedFactions: [West]), Anchor("turning", $"{Shift(West, -100)}, {Shift(Woodfolk, +20)}"));

        var run = Run.Start(scenario, seed: 1);
        run.SimulateTick();

        Assert.Equal((80, Side.Good), (run.DispositionOf(West), run.SideOfFaction(West)));
        Assert.Equal((60, Side.Good), (run.DispositionOf(Woodfolk), run.SideOfFaction(Woodfolk)));
        Assert.Equal([new SkippedEffect(0, "turning", scenario.Anchors[0].Effects[0], West)], run.SkippedEffects);
        Assert.Equal(
            [
                "23 September 3018: turning fires.",
                "23 September 3018: part of the turning comes to nothing for The West.",
                "23 September 3018: The Woodfolk join the good side.",
            ],
            run.Chronicle.Entries.Skip(1).Select(e => e.Text));
    }

    [Theory]
    [InlineData(40, new[] { +100, -50 }, 50, Side.Good)]
    [InlineData(-80, new[] { -50, +71 }, -29, Side.Neutral)]
    public void ADispositionStaysBetweenMinusAndPlusAHundred(int start, int[] shifts, int disposition, Side side)
    {
        var run = Run.Start(Load(Json(woodfolk: start), Anchor("shifts", string.Join(", ", shifts.Select(by => Shift(Woodfolk, by))))), seed: 1);

        run.SimulateTick();

        Assert.Equal((disposition, side), (run.DispositionOf(Woodfolk), run.SideOfFaction(Woodfolk)));
    }
}
