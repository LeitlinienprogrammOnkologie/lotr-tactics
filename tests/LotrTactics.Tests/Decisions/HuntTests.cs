using LotrTactics.Core.Characters;
using LotrTactics.Core.Maps;
using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;

namespace LotrTactics.Tests.Decisions;

/// <summary>
/// A hunt goal (design §7) moves its hunters by what their faction believes about the quarry, never by where the quarry
/// truly is (ADR-0002). A fresh sighting is ridden for. A stale one is searched around, ever wider as it ages. With no
/// sighting at all, the hunters search the whole map and find their quarry only by chance. The scenarios are on
/// <see cref="HuntScenario.Map"/>, with the riders starting at Southmoor.
/// </summary>
public class HuntTests
{
    private static readonly string[] WayToEastmoor =
    [
        "The riders set out from Southmoor for Southfield.",
        "The riders set out from Southfield for the Crossroads.",
        "The riders set out from the Crossroads for Eastfield.",
        "The riders set out from Eastfield for Eastmoor.",
    ];

    [Fact]
    public void WithAFreshSightingTheHuntersRideTheQuickestWayToItAndStayWhileItIsRenewed()
    {
        // The watch keeps its eyes on the walker at Eastmoor, renewing the sighting nearly every day.
        var scenario = HuntScenario.Load(HuntScenario.Json(walkerAt: "eastmoor", walkerStealth: 1, watchAt: "eastmoor"));

        foreach (var run in RunsSightedOnTheFirstDay(scenario))
        {
            Step(run, times: 5);
            Assert.Equal(WayToEastmoor, RiderDepartures(run));
            Assert.Equal(new AtPlace("eastmoor"), Riders(run).Position);

            Step(run, times: 5);
            Assert.Equal(new AtPlace("eastmoor"), Riders(run).Position);
        }
    }

    [Fact]
    public void AFreshSightingOnARouteSendsTheHuntersWhereTheQuarryWasMakingFor()
    {
        // On the first day the watch, walking to Eastfield, passes the walker on the way to Eastmoor. Nobody sees the
        // walker after that, but the sighting stays fresh for ten days.
        var scenario = HuntScenario.Load(HuntScenario.Json(
            walkerAt: "eastfield", walkerGoes: "eastmoor", walkerStealth: 1, watchAt: "eastmoor", watchGoes: "eastfield", staleAfter: 10));

        foreach (var run in RunsSightedOnTheFirstDay(scenario))
        {
            Assert.IsType<OnRoute>(run.BeliefsOf(HuntScenario.Hunters).WhereIs("walker")?.Position);

            Step(run, times: 5);

            Assert.Equal(WayToEastmoor, RiderDepartures(run));
            Assert.Equal(new AtPlace("eastmoor"), Riders(run).Position);
        }
    }

    [Fact]
    public void OnceTheSightingIsStaleTheHuntersSearchAroundItReachingOneDayFurtherForEachDayItHasBeenStale()
    {
        // The watch at the Crossroads sees the walker arrive on the first day, then lose themself on the thirty-day road
        // to Farhaven. The sighting is fresh for two days, so from the fourth day (tick 3) the riders search around the
        // Crossroads: on tick t, no further out than t - 2 days.
        var scenario = HuntScenario.Load(HuntScenario.Json(
            walkerAt: "northfield", walkerGoes: "farhaven", walkerStealth: 1, watchAt: "crossroads", staleAfter: 2, searchWidening: 1));
        var searched = new HashSet<string>(StringComparer.Ordinal);

        foreach (var run in RunsSightedOnTheFirstDay(scenario))
        {
            Assert.Equal(new AtPlace("crossroads"), run.BeliefsOf(HuntScenario.Hunters).WhereIs("walker")?.Position);
            Step(run, times: 2);
            Assert.Equal(new AtPlace("crossroads"), Riders(run).Position);

            var searchedInThisRun = new HashSet<string>(StringComparer.Ordinal);
            for (int tick = 3; tick <= 16; tick++)
            {
                run.Step();
                string place = Riders(run).Position switch
                {
                    AtPlace at => at.Place,
                    OnRoute on => on.To,
                    _ => throw new InvalidOperationException(),
                };
                Assert.InRange(HuntScenario.DaysFromCrossroads[place], 0, tick - 2);
                searchedInThisRun.Add(place);
            }

            Assert.NotEqual(["crossroads"], searchedInThisRun);
            searched.UnionWith(searchedInThisRun);
        }

        Assert.Contains(searched, place => HuntScenario.DaysFromCrossroads[place] >= 2);
    }

    [Fact]
    public void WithoutASightingTheHuntersRideTheSameWayWhereverTheQuarryTrulyIs()
    {
        // Nobody watches. The walker hides at Northmoor in one scenario and at Eastmoor in the other.
        var atNorthmoor = HuntScenario.Load(HuntScenario.Json(walkerAt: "northmoor"));
        var atEastmoor = HuntScenario.Load(HuntScenario.Json(walkerAt: "eastmoor"));
        var ridden = new HashSet<Position>();

        for (ulong seed = 1; seed <= 30; seed++)
        {
            var one = Run.Start(atNorthmoor, seed);
            var other = Run.Start(atEastmoor, seed);
            while (!one.IsOver && !other.IsOver)
            {
                one.Step();
                other.Step();

                // Until either run's riders find the walker, they decide on the same beliefs: none.
                Assert.Equal(Riders(one).Position, Riders(other).Position);
                ridden.Add(Riders(one).Position);
                if (HuntersHaveSeenTheWalker(one) || HuntersHaveSeenTheWalker(other))
                {
                    break;
                }
            }
        }

        Assert.Contains(new AtPlace("northfield"), ridden);
        Assert.Contains(new AtPlace("eastfield"), ridden);
    }

    [Fact]
    public void WithoutASightingTheHuntersFindTheirQuarryOnlyWhenTheirSearchHappensToBringThemToIt()
    {
        var scenario = HuntScenario.Load(HuntScenario.Json(walkerAt: "northmoor"));

        var runs = Enumerable.Range(1, 30).Select(seed => Run.Complete(scenario, (ulong)seed)).ToList();

        var found = runs.Where(HuntersHaveSeenTheWalker).ToList();
        Assert.NotEmpty(found);
        Assert.NotEqual(runs.Count, found.Count);
        foreach (var run in found)
        {
            var first = run.Chronicle.ViewOf(HuntScenario.Hunters).First(e => e.Text.Contains(" spot ", StringComparison.Ordinal));
            Assert.EndsWith(": The riders spot The walkers at Northmoor.", first.Text, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void TheChronicleReportsTheHuntersMovementsAsKnownOnlyToTheirFactionUntilSomeoneElseSpotsThem()
    {
        // The riders ride for the walker at Eastmoor, unseen on the way. The sharp-eyed walker spots them as they arrive.
        var scenario = HuntScenario.Load(HuntScenario.Json(walkerAt: "eastmoor", walkerStealth: 1, walkerPerception: 10, riderStealth: 1, watchAt: "eastmoor"));

        foreach (var run in RunsSightedOnTheFirstDay(scenario))
        {
            Step(run, times: 5);

            var spotted = run.Chronicle.Entries.FirstOrDefault(e => e.Text.EndsWith(": The walkers spot The riders at Eastmoor.", StringComparison.Ordinal));
            Assert.NotNull(spotted);
            var movements = run.Chronicle.Entries.Where(e => e.Text.Contains(": The riders set out", StringComparison.Ordinal)
                || e.Text.Contains(": The riders arrive", StringComparison.Ordinal)).ToList();
            Assert.Equal(4 + 3, movements.Count(e => e.Tick < spotted.Tick)); // four departures, and arrivals at Southfield, the Crossroads and Eastfield
            Assert.All(movements.Where(e => e.Tick < spotted.Tick), e => Assert.Equal([HuntScenario.Hunters], e.KnownTo));
            Assert.Equal(
                [(spotted.Date + ": The riders arrive at Eastmoor.", [HuntScenario.Travellers, HuntScenario.Hunters])],
                movements.Where(e => e.Tick == spotted.Tick).Select(e => (e.Text, e.KnownTo.ToArray())));
        }
    }

    /// <summary>
    /// Runs of <paramref name="scenario"/> for seeds 1 to 20, each after its first tick, in which the hunters sighted the
    /// walker on that tick. The watch's chance is 0.989 a day, so nearly every seed qualifies.
    /// </summary>
    private static List<Run> RunsSightedOnTheFirstDay(Scenario scenario)
    {
        var runs = new List<Run>();
        for (ulong seed = 1; seed <= 20; seed++)
        {
            var run = Run.Start(scenario, seed);
            run.Step();
            if (run.BeliefsOf(HuntScenario.Hunters).WhereIs("walker")?.Tick == 0)
            {
                runs.Add(run);
            }
        }

        Assert.True(runs.Count >= 18, $"Only {runs.Count} of 20 seeds sighted the walker on the first day.");
        return runs;
    }

    /// <summary>The riders' departures so far, without their dates.</summary>
    private static List<string> RiderDepartures(Run run) =>
        run.Chronicle.Entries
            .Select(e => e.Text[(e.Text.IndexOf(": ", StringComparison.Ordinal) + 2)..])
            .Where(text => text.StartsWith("The riders set out", StringComparison.Ordinal))
            .ToList();

    private static Company Riders(Run run) => Assert.Single(run.Companies, c => c.Id == "riders");

    private static bool HuntersHaveSeenTheWalker(Run run) => run.BeliefsOf(HuntScenario.Hunters).WhereIs("walker") is not null;

    private static void Step(Run run, int times)
    {
        for (int i = 0; i < times; i++)
        {
            run.Step();
        }
    }
}
