using LotrTactics.Core.Factions;
using LotrTactics.Core.Maps;
using LotrTactics.Core.Runs;
using LotrTactics.Tests.Armies;
using LotrTactics.Tests.Runs;
using static LotrTactics.Tests.Sway.SwayScenario;
using LotrTactics.Tests.Scenarios;

namespace LotrTactics.Tests.Sway;

/// <summary>
/// Harm to the places a faction cares about sways it (design §8, spec "Events"): at the end of each day, each side that
/// had an army standing at such a place, fighting there or capturing it that day moves the faction away from that side
/// by the scenario's harm shift, once per side per place per day. The scenarios are <see cref="SwayScenario"/>s with a
/// harm shift of 10, their armies mostly at Brookend, where no character stands.
/// </summary>
public class HarmTests
{
    private const string Sway = "\"harmShift\": 10";

    [Fact]
    public void AnEvilArmyHoldingAPlaceANeutralFactionCaresAboutMovesItTowardsGoodEachDayUntilItJoinsTheGoodSide()
    {
        var run = Run.Start(Load(WithSway(Json(cares: [(Woodfolk, ["brookend"])], armies: [ArmyScenario.Army("horde", East, "brookend")]), Sway)), seed: 1);

        var days = new List<(int, Side)>();
        for (int day = 0; day < 4; day++)
        {
            run.SimulateTick();
            days.Add((run.DispositionOf(Woodfolk), run.SideOfFaction(Woodfolk)));
        }

        Assert.Equal([(50, Side.Neutral), (60, TestSides.Good), (70, TestSides.Good), (80, TestSides.Good)], days);
        Assert.Equal([new SideChange(1, Woodfolk, Side.Neutral, TestSides.Good)], run.SideChanges);
        Assert.Equal("24 September 3018: The Woodfolk join the good side.", run.Chronicle.Entries.Last(e => e.Tick == 1).Text);
    }

    [Fact]
    public void TwoArmiesOfOneSideAtAPlaceCountOnce()
    {
        var run = Run.Start(
            Load(WithSway(Json(cares: [(Woodfolk, ["brookend"])], armies: [ArmyScenario.Army("horde", East, "brookend"), ArmyScenario.Army("reavers", East, "brookend")]), Sway)),
            seed: 1);

        run.SimulateTick();

        Assert.Equal(50, run.DispositionOf(Woodfolk));
    }

    [Fact]
    public void ABattleCountsOnceADayForEachSideWithAnArmyInItEvenOneDestroyedInItsFirstRound()
    {
        // Without noise, at a casualty rate of 0.5, the horde (1000) destroy the guard (300) at Brookend in the first
        // round. That day the good side fought there and the evil side fought, stood and took the place, so the harm
        // cancels out. The next day only the horde stand there.
        var run = Run.Start(
            Load(WithSway(Json(
                cares: [(Woodfolk, ["brookend"])],
                armies: [ArmyScenario.Army("horde", East, "brookend", strength: 1000, morale: 100), ArmyScenario.Army("guard", West, "brookend", strength: 300, morale: 100)],
                battles: ArmyScenario.BattleSection(casualtyRate: 0.5, noise: 0)), Sway)),
            seed: 1);

        run.SimulateTick();
        Assert.Equal(["horde"], run.Armies.Select(a => a.Id));
        Assert.Equal(40, run.DispositionOf(Woodfolk));

        run.SimulateTick();
        Assert.Equal(50, run.DispositionOf(Woodfolk));
    }

    [Theory]
    [InlineData(East, 90)]
    [InlineData(West, 80)]
    [InlineData(Woodfolk, 80)]
    public void OnlyASideTheFactionIsNotOnHarmsItSoItsOwnSidesArmiesAndNeutralArmiesDoNot(string army, int disposition)
    {
        var run = Run.Start(Load(WithSway(Json(cares: [(West, ["brookend"])], armies: [ArmyScenario.Army("host", army, "brookend")]), Sway)), seed: 1);

        run.SimulateTick();

        Assert.Equal(disposition, run.DispositionOf(West));
    }

    [Fact]
    public void AFixedFactionDoesNotMove()
    {
        var run = Run.Start(
            Load(WithSway(Json(cares: [(Woodfolk, ["brookend"])], fixedFactions: [Woodfolk], armies: [ArmyScenario.Army("horde", East, "brookend")]), Sway)),
            seed: 1);

        run.SimulateTicks(3);

        Assert.Equal((40, Side.Neutral), (run.DispositionOf(Woodfolk), run.SideOfFaction(Woodfolk)));
        Assert.Empty(run.SideChanges);
    }

    [Fact]
    public void AnArmyThatMarchesOffFromOrThroughAPlaceOrIsOnARouteAtTheEndOfTheDayDoesNotCount()
    {
        // At a march pace of 0.5 the riders leave Ashford, pass Brookend and end the first day on the way to Coldwell.
        var run = Run.Start(
            Load(WithSway(Json(
                cares: [(Woodfolk, ["ashford", "brookend"])],
                armies: [ArmyScenario.Army("riders", East, "ashford", marchPace: 0.5m, goes: "coldwell")]), Sway)),
            seed: 1);

        run.SimulateTick();
        Assert.Equal(
            [
                "23 September 3018: The riders march from Ashford for Brookend.",
                "23 September 3018: The riders arrive at Brookend.",
                "23 September 3018: The riders march from Brookend for Coldwell.",
            ],
            run.Chronicle.Entries.Skip(1).Select(e => e.Text));
        Assert.IsType<OnRoute>(run.Armies.Single().Position);
        Assert.Equal(40, run.DispositionOf(Woodfolk));

        run.SimulateTick();
        Assert.Equal(new AtPlace("coldwell"), run.Armies.Single().Position);
        Assert.Equal(40, run.DispositionOf(Woodfolk));
    }

    [Fact]
    public void HarmReadsTheSidesAsTheDayLeftThemSoAnArmyWhoseFactionItSwaysHarmsAsItsNewSideOnlyTheNextDay()
    {
        // The West start neutral at +55, and the horde at Brookend take them to +65, the good side, on the first day.
        // Their own army at Dunmere, which the Woodfolk care about, was neutral that day, so it harms the Woodfolk only
        // from the second day.
        var run = Run.Start(
            Load(WithSway(Json(
                west: 55,
                cares: [(West, ["brookend"]), (Woodfolk, ["dunmere"])],
                armies: [ArmyScenario.Army("horde", East, "brookend"), ArmyScenario.Army("watch", West, "dunmere")]), Sway)),
            seed: 1);

        run.SimulateTick();
        Assert.Equal((65, TestSides.Good, 40), (run.DispositionOf(West), run.SideOfFaction(West), run.DispositionOf(Woodfolk)));

        run.SimulateTick();
        Assert.Equal((75, 30), (run.DispositionOf(West), run.DispositionOf(Woodfolk)));
    }

    [Fact]
    public void HarmComesAtTheEndOfTheDayAfterItsCapturesAndAnchorsSoAnAnchorSeesTheChangeOfSideTheNextDay()
    {
        var run = Run.Start(
            Load(
                WithSway(Json(woodfolk: 50, cares: [(Woodfolk, ["brookend"])], armies: [ArmyScenario.Army("horde", East, "brookend")]), Sway),
                Anchor("rising", "", preconditions: OnSide(Woodfolk, "good"))),
            seed: 1);

        run.SimulateTick();
        Assert.Equal(
            ["23 September 3018: The horde take Brookend for The East.", "23 September 3018: The Woodfolk join the good side."],
            run.Chronicle.Entries.Skip(1).Select(e => e.Text));
        Assert.Empty(run.AnchorRolls);

        run.SimulateTick();
        Assert.Equal(1, Assert.Single(run.AnchorRolls).Tick);
    }
}
