using LotrTactics.Core.Beliefs;
using LotrTactics.Core.Maps;
using LotrTactics.Core.Runs;
using LotrTactics.Tests.Runs;

namespace LotrTactics.Tests.Beliefs;

/// <summary>
/// Each day, a company searches every company of another faction at its place or on its route: a detection contest of
/// its best perception against the other's weakest stealth (design §9). A success gives the searcher's faction a
/// sighting, which it holds as a belief about where that company and its members are (design §6).
/// </summary>
public class DetectionTests
{
    [Fact]
    public void ACompanySpottedAtTheSearchersPlaceBecomesASightingWithItsDateAndPosition()
    {
        // The walkers reach Brookend on the second day, where a sharp-eyed watch stands. Their chance is 0.989.
        var run = Run.Start(WatchScenario.Load(WatchScenario.Json(walkersGo: "brookend", walkerStealth: 1, friendStealth: 1, watcherPerception: 10)), seed: 1);

        run.SimulateTicks(2);

        var watchers = run.BeliefsOf(WatchScenario.Watchers);
        var expected = new PositionBelief(new AtPlace("brookend"), Tick: 1, Date: run.Scenario.Calendar.Parse("24 September 3018"));
        Assert.Equal(expected, watchers.WhereIsCompany("walkers"));
        Assert.Equal(expected, watchers.WhereIs("walker"));
        Assert.Equal(expected, watchers.WhereIs("friend"));
        Assert.Equal("24 September 3018: The watch spot The walkers at Brookend.", run.Chronicle.Entries[^1].Text);
    }

    [Fact]
    public void ACompanySpottedOnTheSearchersRouteIsBelievedToBeOnItGoingTheWayItWas()
    {
        // The walkers and the watch set out towards each other on the road between Ashford and Brookend.
        var run = Run.Start(
            WatchScenario.Load(WatchScenario.Json(walkersGo: "brookend", watchGoes: "ashford", walkerStealth: 1, friendStealth: 1, watcherPerception: 10)),
            seed: 1);

        run.SimulateTick();

        Assert.Equal(
            new OnRoute("ashford-brookend", From: "ashford", To: "brookend", DaysTravelled: 1),
            run.BeliefsOf(WatchScenario.Watchers).WhereIsCompany("walkers")?.Position);
        Assert.Contains("23 September 3018: The watch spot The walkers between Ashford and Brookend.", run.Chronicle.Entries.Select(e => e.Text));
    }

    [Fact]
    public void ABeliefKeepsTheLastKnownPositionAndGrowsStaleWhileTheCompanyMovesOn()
    {
        // The watch walks beside the walkers on the first day, then stops at Brookend while they go on to Coldwell.
        var run = Run.Start(
            WatchScenario.Load(WatchScenario.Json(
                walkersGo: "coldwell", watchAt: "ashford", watchGoes: "brookend", walkerStealth: 1, friendStealth: 1, watcherPerception: 10)),
            seed: 1);
        var lastSeen = new OnRoute("ashford-brookend", From: "ashford", To: "brookend", DaysTravelled: 1);

        run.SimulateTick();
        var belief = run.BeliefsOf(WatchScenario.Watchers).WhereIs("walker");
        Assert.Equal((lastSeen, 0), (belief?.Position, belief?.Tick));
        Assert.Equal(1, belief?.AgeOn(run.Tick));

        run.SimulateTicks(4);

        Assert.Equal(new AtPlace("coldwell"), Assert.Single(run.Companies, c => c.Id == "walkers").Position);
        Assert.Equal(belief, run.BeliefsOf(WatchScenario.Watchers).WhereIs("walker"));
        Assert.Equal(5, belief?.AgeOn(run.Tick));
    }

    [Fact]
    public void CompaniesAtDifferentPlacesNeverSpotEachOther()
    {
        var run = Run.Start(
            WatchScenario.Load(WatchScenario.Json(walkersGo: "brookend", watchAt: "dunmere", walkerStealth: 1, friendStealth: 1, watcherPerception: 10)),
            seed: 1);

        run.SimulateTicks(10);

        Assert.Empty(run.BeliefsOf(WatchScenario.Watchers).Companies);
        Assert.Empty(run.BeliefsOf(WatchScenario.Travellers).Companies);
        Assert.DoesNotContain(run.Chronicle.Entries, e => e.Text.Contains("spot", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("1", true)]      // after a day's walk the walkers are half a day short of Brookend: within reach
    [InlineData("0.5", true)]
    [InlineData("0.25", false)]  // too far to see
    [InlineData(null, false)]    // a scenario that gives no reach sees only its own place and route
    public void ACompanyAtAPlaceSeesACompanyOnARouteFromItWithinTheScenariosReach(string? reach, bool seen)
    {
        // The walkers set out from Ashford for Brookend, a day and a half away, where the sharp-eyed watch waits.
        var run = Run.Start(
            WatchScenario.Load(WatchScenario.Json(walkersGo: "brookend", walkerStealth: 1, friendStealth: 1, watcherPerception: 10, reach: reach)),
            seed: 1);

        run.SimulateTick();

        Assert.Equal(
            seen ? new OnRoute("ashford-brookend", From: "ashford", To: "brookend", DaysTravelled: 1) : null,
            run.BeliefsOf(WatchScenario.Watchers).WhereIsCompany("walkers")?.Position);
    }

    [Fact]
    public void ACompanyOnARouteSeesACompanyAtThePlaceItIsComingToWithinReach()
    {
        // The walkers, sharp-eyed now, look ahead to Brookend, where the watch, easy to see, waits.
        var scenario = WatchScenario.Load(WatchScenario.Json(walkersGo: "brookend", walkerPerception: 10, reach: "1"));
        int seen = 0;

        for (ulong seed = 1; seed <= 20; seed++)
        {
            var run = Run.Start(scenario, seed);
            run.SimulateTick();
            seen += run.BeliefsOf(WatchScenario.Travellers).WhereIsCompany("watch")?.Position == new AtPlace("brookend") ? 1 : 0;
        }

        Assert.True(seen >= 15, $"The walkers saw the watch ahead in {seen} of 20 runs.");
    }

    [Fact]
    public void ADetectionReachBelowZeroIsRejected()
    {
        var problem = Assert.Throws<LotrTactics.Core.Scenarios.ScenarioException>(
            () => WatchScenario.Load(WatchScenario.Json(reach: "-1")));

        Assert.Contains("detection.reach must be 0 or more, but is -1.", problem.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void CompaniesOfTheSameFactionDoNotSearchForEachOther()
    {
        var run = Run.Start(
            WatchScenario.Load(WatchScenario.Json(walkersGo: "brookend", walkerStealth: 1, friendStealth: 1, watcherPerception: 10, oneFaction: true)),
            seed: 1);

        run.SimulateTicks(10);

        Assert.Empty(run.BeliefsOf(WatchScenario.Travellers).Companies);
        Assert.DoesNotContain(run.Chronicle.Entries, e => e.Text.Contains("spot", StringComparison.Ordinal));
    }

    [Fact]
    public void TheSearchersBestPerceptionIsSetAgainstTheWeakestStealthOfTheCompanyItSearches()
    {
        // The lookout's 7 against the friend's 5 gives a chance of 0.731 (Contest tests). Pairing any other ratings
        // here would give 0.269 or less.
        var scenario = WatchScenario.Load(
            WatchScenario.Json(walkersGo: "brookend", walkerStealth: 9, friendStealth: 5, watcherPerception: 3, lookoutPerception: 7));
        const int Seeds = 2000;

        int spotted = 0;
        for (ulong seed = 1; seed <= Seeds; seed++)
        {
            var run = Run.Start(scenario, seed);
            run.SimulateTicks(2);
            spotted += run.BeliefsOf(WatchScenario.Watchers).WhereIsCompany("walkers") is null ? 0 : 1;
        }

        Assert.Equal(0.731, spotted / (double)Seeds, tolerance: 0.03);
    }

    [Fact]
    public void ASightingIsWrittenInTheChronicleOnlyWhenItSeesTheCompanySomewhereNew()
    {
        // The watch walks beside the walkers to Brookend, and they all stay there. The watch renews its sighting every day.
        var run = Run.Start(
            WatchScenario.Load(WatchScenario.Json(
                walkersGo: "brookend", watchAt: "ashford", watchGoes: "brookend", walkerStealth: 1, friendStealth: 1, watcherPerception: 10)),
            seed: 1);

        run.SimulateTicks(10);

        Assert.Equal(9, run.BeliefsOf(WatchScenario.Watchers).WhereIsCompany("walkers")?.Tick);
        Assert.Equal(
            [
                "23 September 3018: The watch spot The walkers between Ashford and Brookend.",
                "24 September 3018: The watch spot The walkers at Brookend.",
            ],
            run.Chronicle.Entries.Select(e => e.Text).Where(t => t.Contains("The watch spot", StringComparison.Ordinal)));
    }

    [Fact]
    public void ASightingAfterADayWithoutOneIsWrittenAgain()
    {
        // The walkers join the watch at Brookend on the second day. With even ratings, the watch sees them on about
        // half the days after that.
        var scenario = WatchScenario.Load(WatchScenario.Json(walkersGo: "brookend"));
        int quietened = 0, rewritten = 0;

        for (ulong seed = 1; seed <= 5; seed++)
        {
            var run = Run.Start(scenario, seed);
            var seenOn = new List<int>();
            for (int tick = 0; tick < 20; tick++)
            {
                run.SimulateTick();
                if (run.BeliefsOf(WatchScenario.Watchers).WhereIsCompany("walkers")?.Tick == tick)
                {
                    seenOn.Add(tick);
                }
            }

            var news = seenOn.Where(tick => !seenOn.Contains(tick - 1)).ToList();
            Assert.Equal(
                news,
                run.Chronicle.Entries.Where(e => e.Text.Contains("The watch spot The walkers at Brookend.", StringComparison.Ordinal)).Select(e => e.Tick));
            quietened += seenOn.Count - news.Count;
            rewritten += news.Count - 1;
        }

        Assert.True(quietened > 0 && rewritten > 0, $"{quietened} sightings were quietened and {rewritten} written again.");
    }

    [Fact]
    public void TheSameSeedAlwaysGivesTheSameSightings()
    {
        var scenario = WatchScenario.Load(WatchScenario.Json(walkersGo: "coldwell", watchGoes: "ashford"));

        for (ulong seed = 1; seed <= 20; seed++)
        {
            var first = Run.Complete(scenario, seed);
            var second = Run.Complete(scenario, seed);

            Assert.Equal(first.Chronicle.ToText(), second.Chronicle.ToText());
            Assert.Equal(
                first.BeliefsOf(WatchScenario.Watchers).Companies.ToList(),
                second.BeliefsOf(WatchScenario.Watchers).Companies.ToList());
        }
    }

}
