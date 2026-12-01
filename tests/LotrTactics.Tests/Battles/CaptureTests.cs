using LotrTactics.Core.Runs;
using LotrTactics.Tests.Runs;
using static LotrTactics.Tests.Armies.ArmyScenario;
using static LotrTactics.Tests.Battles.RetreatAndRoutTests;

namespace LotrTactics.Tests.Battles;

/// <summary>
/// A battle can win a place (spec "Battles"): at the end of a tick, a place whose owner's side has no army there, and
/// where an army of the other side stands, passes to that army's faction. A place with no owner goes to the first army
/// of either side to hold it alone. The chronicle tells of it, known to the old and new owners.
/// </summary>
public class CaptureTests
{
    [Fact]
    public void APlaceWhereOnlyTheOtherSidesArmyStandsChangesOwnerAtTheEndOfTheTick()
    {
        var run = Run.Start(
            Load(Json(armies: [Army("raiders", "east", "brookend")], places: [Place("brookend", owner: "west")])),
            seed: 1);
        Assert.Equal("west", run.OwnerOf("brookend"));

        run.SimulateTick();

        Assert.Equal("east", run.OwnerOf("brookend"));
        Assert.Equal(
            [
                "23 September 3018: the run starts. [west, east, hillfolk]",
                "23 September 3018: The raiders take Brookend for The East. [west, east]",
            ],
            KnownWithoutSightings(run));
        Assert.Equal([new Capture("brookend", "west", "east", "raiders", 0)], run.Captures);
    }

    [Fact]
    public void APlaceWithNoOwnerGoesToTheFirstArmyOfEitherSideToHoldItAloneOnceTheBattleThereIsWon()
    {
        // Without noise, at a casualty rate of 0.5, the guard (1000) destroy the raiders (300) at Brookend in the first
        // round and lose 150. The herders, who are neutral, take nothing.
        var run = Run.Start(
            Load(Json(
                armies:
                [
                    Army("guard", "west", "brookend", strength: 1000, morale: 100),
                    Army("raiders", "east", "brookend", strength: 300, morale: 100),
                    Army("herders", "hillfolk", "coldwell"),
                ],
                battles: BattleSection(casualtyRate: 0.5, noise: 0))),
            seed: 1);

        run.SimulateTicks(2);

        Assert.Equal("west", run.OwnerOf("brookend"));
        Assert.Null(run.OwnerOf("coldwell"));
        Assert.Equal([new Capture("brookend", null, "west", "guard", 0)], run.Captures);
        Assert.Equal(
            [
                "23 September 3018: the run starts. [west, east, hillfolk]",
                "23 September 3018: battle is joined at Brookend. [west, east]",
                "23 September 3018: The raiders are destroyed at Brookend. [west, east]",
                "23 September 3018: the battle at Brookend ends after 1 days; the good side lost 150 and the evil side 300. [west, east]",
                "23 September 3018: The guard take Brookend for The West. [west]",
            ],
            KnownWithoutSightings(run));
    }

    [Fact]
    public void APlaceIsNotTakenWhileArmiesOfItsOwnersSideStandThere()
    {
        // The garrison and the raiders are evenly matched, so the battle at Brookend goes on for days.
        var run = Run.Start(
            Load(Json(
                armies: [Army("garrison", "west", "brookend", strength: 1000), Army("raiders", "east", "brookend", strength: 1000)],
                places: [Place("brookend", owner: "west")],
                battles: BattleSection(casualtyRate: 0.05))),
            seed: 1);

        run.SimulateTicks(3);

        Assert.Equal(2, run.Armies.Count);
        Assert.Equal("west", run.OwnerOf("brookend"));
        Assert.Empty(run.Captures);
    }

    [Fact]
    public void APlaceANeutralFactionOwnsIsTakenByNoArmy()
    {
        var run = Run.Start(
            Load(Json(armies: [Army("raiders", "east", "brookend")], places: [Place("brookend", owner: "hillfolk")])),
            seed: 1);

        run.SimulateTicks(2);

        Assert.Equal("hillfolk", run.OwnerOf("brookend"));
        Assert.Empty(run.Captures);
    }

    [Fact]
    public void AnArmyOnARouteTakesNothing()
    {
        // The raiders take two days over the 1.5 travel days from Ashford to Brookend, which the West owns.
        var run = Run.Start(
            Load(Json(armies: [Army("raiders", "east", "ashford", goes: "brookend")], places: [Place("ashford", owner: "west"), Place("brookend", owner: "west")])),
            seed: 1);

        run.SimulateTick();
        Assert.Equal(("west", "west"), (run.OwnerOf("ashford"), run.OwnerOf("brookend")));

        run.SimulateTick();
        Assert.Equal(("west", "east"), (run.OwnerOf("ashford"), run.OwnerOf("brookend")));
        Assert.Equal([new Capture("brookend", "west", "east", "raiders", 1)], run.Captures);
    }
}
