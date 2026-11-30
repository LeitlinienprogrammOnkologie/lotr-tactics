using LotrTactics.Core.Maps;
using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;

namespace LotrTactics.Tests.Decisions;

/// <summary>
/// A hunted company weighs its goal against danger (design §7), going only by what its own faction believes about
/// where its hunters are (ADR-0002). The scenarios are on <see cref="WaryScenario.Map"/>: the walkers decide at the
/// Fork on tick 2 between the road by way of Midway (3 days to Town) and the way through Greenwood (4.5 days).
/// </summary>
public class CautionTests
{
    private const string Road = "Midway";

    private const string Detour = "Greenwood";

    [Fact]
    public void TheWalkersTakeTheRoadWhenTheyBelieveNoHuntersAreNearIt()
    {
        var scenario = WaryScenario.Load(WaryScenario.Json(ridersAt: "midway", hunters: WaryScenario.HuntersOf()));

        var run = Run.Start(scenario, seed: 1);
        run.SimulateTick();
        run.SimulateTick();

        Assert.Empty(run.BeliefsOf(WaryScenario.Travellers).Characters);
        Assert.Equal(Road, WayFromTheFork(run));
    }

    [Theory]
    [InlineData("midway", null, "fork", "outpost")] // the scout passes through Midway on the first day and sees the rider there
    [InlineData("town", "midway", "midway", "outpost")] // the scout meets the rider on the road between Midway and Town
    public void TheWalkersTurnOffTheRoadWhenARiderIsBelievedToBeOnIt(string ridersAt, string? ridersGo, string scoutAt, string scoutGoes)
    {
        var scenario = WaryScenario.Load(WaryScenario.Json(
            ridersAt: ridersAt, ridersGo: ridersGo, scoutAt: scoutAt, scoutGoes: scoutGoes, hunters: WaryScenario.HuntersOf(weight: 3, staleAfter: 2)));

        foreach (var run in RunsWhereTheScoutSawTheRiderOnlyOnTheFirstDay(scenario))
        {
            Assert.Equal(Detour, WayFromTheFork(run));
        }
    }

    [Theory]
    [InlineData(3, Detour)]
    [InlineData(2, Detour)]
    [InlineData(1, Road)]
    [InlineData(0, Road)]
    public void TheWalkersIgnoreASightingOfARiderOnTheRoadOnceItHasGoneStale(int staleAfter, string expectedWay)
    {
        // The scout sees the rider at Midway on the first day only, so the sighting is two days old when the walkers decide.
        var scenario = WaryScenario.Load(WaryScenario.Json(
            ridersAt: "midway", scoutAt: "fork", scoutGoes: "outpost", hunters: WaryScenario.HuntersOf(staleAfter: staleAfter)));

        foreach (var run in RunsWhereTheScoutSawTheRiderOnlyOnTheFirstDay(scenario))
        {
            Assert.Equal(expectedWay, WayFromTheFork(run));
        }
    }

    [Fact]
    public void ARiderBelievedAwayFromBothWaysDoesNotTurnTheWalkersOffTheRoad()
    {
        // The scout walks to the Outpost on the first day, finds the rider there and keeps an eye on them.
        var scenario = WaryScenario.Load(WaryScenario.Json(
            ridersAt: "outpost", scoutAt: "town", scoutGoes: "outpost", hunters: WaryScenario.HuntersOf()));

        for (ulong seed = 1; seed <= 20; seed++)
        {
            var run = Run.Start(scenario, seed);
            run.SimulateTick();
            run.SimulateTick();
            Assert.Equal(new AtPlace("outpost"), run.BeliefsOf(WaryScenario.Travellers).WhereIs("rider")?.Position);

            Assert.Equal(Road, WayFromTheFork(run));
        }
    }

    [Fact]
    public void ARiderBelievedOnTheRoadCountsOnlyIfTheirFactionHuntsTheWalker()
    {
        var scenario = WaryScenario.Load(WaryScenario.Json(
            ridersAt: "midway", scoutAt: "fork", scoutGoes: "outpost", hunters: WaryScenario.HuntersOf(factions: "")));

        foreach (var run in RunsWhereTheScoutSawTheRiderOnlyOnTheFirstDay(scenario))
        {
            Assert.Equal(Road, WayFromTheFork(run));
        }
    }

    [Theory]
    [InlineData(null, Road)]
    [InlineData(0.5, Road)] // road: 3 days + 4 danger x 0.5 = 5, against 4.5 + 2 x 0.5 = 5.5 through Greenwood
    [InlineData(1.0, Detour)] // road: 3 + 4 = 7, against 4.5 + 2 = 6.5
    public void TheDangerOfARouteItselfWeighsAsManyTravelDaysAsTheCautionSays(double? dangerWeight, string expectedWay)
    {
        var scenario = WaryScenario.Load(WaryScenario.Json(dangerWeight: dangerWeight));

        Assert.Equal(expectedWay, WayFromTheFork(Run.Start(scenario, seed: 1)));
    }

    [Theory]
    [InlineData(0.5, Detour)] // 4.5 days through Greenwood count as 2.25, against 3 by the road
    [InlineData(0.8, Road)] // they count as 3.6
    public void ARoutePreferenceLeansTheWalkersTowardsASlowerWayWhenItOutweighsTheExtraDays(double factor, string expectedWay)
    {
        var scenario = WaryScenario.Load(WaryScenario.Json(
            routePreferences: $"{WaryScenario.Prefers("fork-greenwood", factor)}, {WaryScenario.Prefers("greenwood-town", factor)}"));

        Assert.Equal(expectedWay, WayFromTheFork(Run.Start(scenario, seed: 1)));
    }

    [Fact]
    public void ARoutePreferenceDoesNotForceTheWayWhenARiderIsBelievedOnIt()
    {
        // The scout reaches Greenwood on the second day and sees the rider there.
        var scenario = WaryScenario.Load(WaryScenario.Json(
            ridersAt: "greenwood",
            scoutAt: "fork",
            scoutGoes: "greenwood",
            hunters: WaryScenario.HuntersOf(),
            routePreferences: $"{WaryScenario.Prefers("fork-greenwood", 0.5)}, {WaryScenario.Prefers("greenwood-town", 0.5)}"));

        int sighted = 0;
        for (ulong seed = 1; seed <= 20; seed++)
        {
            var run = Run.Start(scenario, seed);
            run.SimulateTick();
            run.SimulateTick();
            if (run.BeliefsOf(WaryScenario.Travellers).WhereIs("rider") is { Position: AtPlace { Place: "greenwood" } })
            {
                sighted++;
                Assert.Equal(Road, WayFromTheFork(run));
            }
        }

        Assert.True(sighted >= 18, $"Only {sighted} of 20 seeds sighted the rider at Greenwood.");
    }

    /// <summary>The place the walkers set out for from the Fork, which they decide on tick 2.</summary>
    private static string WayFromTheFork(Run run)
    {
        const string leaving = ": The walkers set out from the Fork for ";
        while (!run.IsOver)
        {
            run.SimulateTick();
            var departure = run.Chronicle.Entries.FirstOrDefault(e => e.Text.Contains(leaving, StringComparison.Ordinal));
            if (departure is not null)
            {
                Assert.Equal(2, departure.Tick);
                return departure.Text[(departure.Text.IndexOf(leaving, StringComparison.Ordinal) + leaving.Length)..].TrimEnd('.');
            }
        }

        throw new InvalidOperationException("The walkers never left the Fork.");
    }

    /// <summary>
    /// Runs of <paramref name="scenario"/> for seeds 1 to 20, each after its first two ticks, in which the scout sighted
    /// the rider on the first day and not again. Its chance is 0.989, so nearly every seed qualifies.
    /// </summary>
    private static List<Run> RunsWhereTheScoutSawTheRiderOnlyOnTheFirstDay(Scenario scenario)
    {
        var runs = new List<Run>();
        for (ulong seed = 1; seed <= 20; seed++)
        {
            var run = Run.Start(scenario, seed);
            run.SimulateTick();
            run.SimulateTick();
            if (run.BeliefsOf(WaryScenario.Travellers).WhereIs("rider")?.Tick == 0)
            {
                Assert.IsType<AtPlace>(Assert.Single(run.Companies, c => c.Id == "walkers").Position);
                runs.Add(run);
            }
        }

        Assert.True(runs.Count >= 18, $"Only {runs.Count} of 20 seeds sighted the rider on the first day.");
        return runs;
    }
}
