using LotrTactics.Core.Characters;
using LotrTactics.Core.Runs;
using LotrTactics.Tests.Encounters;

namespace LotrTactics.Tests.Items;

/// <summary>
/// The drain effect (design §5): each day, the will of whoever holds the item falls by the rate in the item's data
/// (ADR-0005). The scenarios are <see cref="EncounterScenario"/>s with the walker holding the trinket.
/// </summary>
public class DrainTests
{
    [Fact]
    public void TheHoldersWillFallsByTheItemsRateEachDayAndNoOneElses()
    {
        // The riders wait at Coldwell, so nothing happens but the drain.
        var scenario = EncounterScenario.Load(WillScenario.WithPools(
            WillScenario.WithItems(
                EncounterScenario.Json(friend: new Stats(), ridersAt: "coldwell"),
                WillScenario.Item("trinket", holder: "walker", WillScenario.Drain(perDay: 2.5))),
            "walker",
            "\"will\": 60, \"hope\": 30"));
        var run = Run.Start(scenario, seed: 1);
        Assert.Equal(new Pools(Will: 60, Hope: 30), run.PoolsOf("walker"));

        for (int day = 1; day <= 4; day++)
        {
            run.SimulateTick();

            Assert.Equal(new Pools(Will: 60 - (2.5 * day), Hope: 30), run.PoolsOf("walker"));
            Assert.Equal(Pools.Full, run.PoolsOf("friend"));
            Assert.Equal(Pools.Full, run.PoolsOf("rider"));
        }
    }

    [Fact]
    public void TheDrainFollowsTheItemToWhoeverHoldsItAtTheEndOfTheDay()
    {
        // The rider spots the walker nearly always (0.989), and the walker is nearly always taken (0.978), so the rider
        // ends the first day holding the trinket.
        var scenario = EncounterScenario.Load(WillScenario.WithItems(
            EncounterScenario.Json(
                walker: new Stats(Prowess: 1, Stealth: 1, Perception: 1), rider: new Stats(Prowess: 10, Stealth: 10, Perception: 10)),
            WillScenario.Item("trinket", holder: "walker", WillScenario.Drain(perDay: 3))));

        for (ulong seed = 1; seed <= 20; seed++)
        {
            var run = Run.Start(scenario, seed);
            run.SimulateTick();
            run.SimulateTick();

            Assert.Equal("rider", run.HolderOf("trinket"));
            Assert.Equal(Pools.Full, run.PoolsOf("walker"));
            Assert.Equal(Pools.Full with { Will = 94 }, run.PoolsOf("rider"));
        }
    }

    [Fact]
    public void AWillDrainsNoLowerThanZero()
    {
        var scenario = EncounterScenario.Load(WillScenario.WithPools(
            WillScenario.WithItems(
                EncounterScenario.Json(ridersAt: "coldwell"), WillScenario.Item("trinket", holder: "walker", WillScenario.Drain(perDay: 4))),
            "walker",
            "\"will\": 10"));
        var run = Run.Start(scenario, seed: 1);

        var wills = new List<double>();
        for (int day = 1; day <= 4; day++)
        {
            run.SimulateTick();
            wills.Add(run.PoolsOf("walker").Will);
        }

        Assert.Equal([6, 2, 0, 0], wills);
    }
}
