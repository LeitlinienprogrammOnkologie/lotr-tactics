using LotrTactics.Core.Maps;
using LotrTactics.Core.Runs;
using LotrTactics.Tests.Runs;
using static LotrTactics.Tests.Armies.ArmyScenario;

namespace LotrTactics.Tests.Battles;

/// <summary>
/// A battle ends the way design §9 describes (spec "Battles"): an army whose morale falls below the break threshold
/// after a round retreats along a route to an adjacent place with no hostile army, preferring a place its side owns.
/// With no such route, or with morale below the rout threshold, it routs and leaves the run. The chronicle tells of
/// retreats and routs, known to the factions at the battle.
/// </summary>
public class RetreatAndRoutTests
{
    // Without noise, at a casualty rate of 0.5: in the first round at Brookend the raiders lose 1000 * 0.5 = 500 of 600,
    // falling to 100 - 100 * 500/600 = 16.67 morale, below a break threshold of 30 and above a rout threshold of 10;
    // the guard lose 600 * 0.5 = 300 and fall to 70 morale. Brookend's routes lead to Coldwell (1 day) and Ashford (1.5).
    private static readonly string Breaking = BattleSection(casualtyRate: 0.5, noise: 0, breakThreshold: 30, routThreshold: 10);

    private static string[] AtBrookend(params string[] others) =>
        [Army("guard", "west", "brookend", strength: 1000, morale: 100), Army("raiders", "east", "brookend", strength: 600, morale: 100), .. others];

    [Fact]
    public void ABrokenArmyRetreatsToAnAdjacentPlaceItsSideOwnsAndTheBattleEnds()
    {
        var run = Run.Start(
            Load(Json(armies: AtBrookend(), places: [Place("ashford", owner: "east")], battles: Breaking)),
            seed: 1);

        run.SimulateTick();

        Assert.Equal(
            [("guard", 700, "at brookend"), ("raiders", 100, "on the way to ashford")],
            run.Armies.Select(a => (a.Id, a.Strength, Where(a))));
        Assert.Equal(
            [
                "23 September 3018: the run starts. [west, east, hillfolk]",
                "23 September 3018: battle is joined at Brookend. [west, east]",
                "23 September 3018: The raiders fall back from Brookend to Ashford. [west, east]",
                "23 September 3018: the battle at Brookend ends after 1 days; the good side lost 300 and the evil side 500. [west, east]",
                "23 September 3018: The guard take Brookend for The West. [west]",
            ],
            KnownWithoutSightings(run));

        run.SimulateTicks(2);
        Assert.Equal("at ashford", Where(run.Armies.Single(a => a.Id == "raiders")));
    }

    [Fact]
    public void ABrokenArmyDoesNotRetreatToAPlaceWhereAnArmyOfTheOtherSideStands()
    {
        var run = Run.Start(
            Load(Json(
                armies: AtBrookend(Army("watch", "west", "ashford", strength: 50)),
                places: [Place("ashford", owner: "east")],
                battles: Breaking)),
            seed: 1);

        run.SimulateTick();

        Assert.Equal("on the way to coldwell", Where(run.Armies.Single(a => a.Id == "raiders")));
        Assert.Contains("23 September 3018: The raiders fall back from Brookend to Coldwell. [west, east]", KnownWithoutSightings(run));
    }

    [Fact]
    public void ABrokenArmyWithNowhereToRetreatToRoutsAndLeavesTheRun()
    {
        // A neutral army at Coldwell is no danger to the raiders, but the watch at Ashford and the pickets at Coldwell are.
        string[] armies = AtBrookend(Army("watch", "west", "ashford", strength: 50), Army("herders", "hillfolk", "coldwell", strength: 50));
        var open = Run.Start(Load(Json(armies: armies, battles: Breaking)), seed: 1);
        var closed = Run.Start(Load(Json(armies: [.. armies, Army("pickets", "west", "coldwell", strength: 50)], battles: Breaking)), seed: 1);

        open.SimulateTick();
        closed.SimulateTick();

        Assert.Equal("on the way to coldwell", Where(open.Armies.Single(a => a.Id == "raiders")));
        Assert.DoesNotContain(closed.Armies, a => a.Id == "raiders");
        Assert.Equal(
            [
                "23 September 3018: the run starts. [west, east, hillfolk]",
                "23 September 3018: battle is joined at Brookend. [west, east]",
                "23 September 3018: The raiders break and scatter at Brookend. [west, east]",
                "23 September 3018: the battle at Brookend ends after 1 days; the good side lost 300 and the evil side 500. [west, east]",
                "23 September 3018: The watch take Ashford for The West. [west]",
                "23 September 3018: The guard take Brookend for The West. [west]",
                "23 September 3018: The pickets take Coldwell for The West. [west]",
            ],
            KnownWithoutSightings(closed));
    }

    [Fact]
    public void AnArmyWhoseMoraleFallsBelowTheRoutThresholdRoutsEvenWithSomewhereToGo()
    {
        var run = Run.Start(
            Load(Json(armies: AtBrookend(), battles: BattleSection(casualtyRate: 0.5, noise: 0, breakThreshold: 30, routThreshold: 20))),
            seed: 1);

        run.SimulateTick();

        Assert.Equal(["guard"], run.Armies.Select(a => a.Id));
        Assert.Contains("23 September 3018: The raiders break and scatter at Brookend. [west, east]", KnownWithoutSightings(run));
    }

    [Fact]
    public void TheBattleGoesOnWhileAnArmyOfTheBrokenSideHoldsTheField()
    {
        // Without noise, at a casualty rate of 0.2, the east loses 1000 * 0.2 = 200 troops, shared by strength: the
        // raiders lose 150 of 600 and fall to 75 morale, the stragglers 50 of 200 and fall from 40 to 15, so they break.
        var run = Run.Start(
            Load(Json(
                armies: AtBrookend(Army("stragglers", "east", "brookend", strength: 200, morale: 40)),
                battles: BattleSection(casualtyRate: 0.2, noise: 0, breakThreshold: 30, routThreshold: 10))),
            seed: 1);

        run.SimulateTick();

        Assert.Equal(
            [("guard", "at brookend"), ("raiders", "at brookend"), ("stragglers", "on the way to coldwell")],
            run.Armies.Select(a => (a.Id, Where(a))));
        Assert.Equal(
            [
                "23 September 3018: the run starts. [west, east, hillfolk]",
                "23 September 3018: battle is joined at Brookend. [west, east]",
                "23 September 3018: The stragglers fall back from Brookend to Coldwell. [west, east]",
            ],
            KnownWithoutSightings(run));
    }

    [Fact]
    public void AtTheStartingThresholdsABeatenArmyBreaksBeforeItIsDestroyed()
    {
        // The raiders lose about 30% of their strength in the first round, falling from 80 to about 50 morale, and about
        // 40% in the second, so their morale breaks, often below the rout threshold, long before their last troop falls.
        // Fought to the end, without thresholds, the guard destroy them in four rounds or so.
        var scenario = Load(Json(armies: [
            Army("guard", "west", "ashford", strength: 3000, morale: 100), Army("raiders", "east", "ashford", strength: 1000, morale: 80)]));

        for (ulong seed = 1; seed <= 20; seed++)
        {
            var run = Run.Complete(scenario, seed);

            Assert.Equal("guard", run.Armies[0].Id);
            Assert.DoesNotContain(run.Chronicle.Entries, e => e.Text.Contains("destroyed", StringComparison.Ordinal));
            Assert.Single(
                run.Chronicle.Entries,
                e => e.Text.Contains("The raiders fall back from Ashford", StringComparison.Ordinal)
                    || e.Text.Contains("The raiders break and scatter at Ashford", StringComparison.Ordinal));
        }
    }

    internal static string Where(Core.Armies.Army army) =>
        army.Position switch
        {
            AtPlace at => $"at {at.Place}",
            OnRoute on => $"on the way to {on.To}",
            _ => "nowhere",
        };

    /// <summary>Every entry but the armies sighting each other, with the factions that know it.</summary>
    internal static List<string> KnownWithoutSightings(Run run) =>
        [.. run.Chronicle.Entries
            .Where(e => !e.Text.Contains(" sight ", StringComparison.Ordinal))
            .Select(e => $"{e.Text} [{string.Join(", ", e.KnownTo)}]")];
}
