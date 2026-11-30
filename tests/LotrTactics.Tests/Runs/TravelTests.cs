using LotrTactics.Core.Characters;
using LotrTactics.Core.Chronicles;
using LotrTactics.Core.Maps;
using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Scenarios;

namespace LotrTactics.Tests.Runs;

/// <summary>
/// Companies travel along the map's routes towards their goals, one day of travel per tick. The scenarios are on
/// <see cref="TestScenario.TravelMap"/>, with a company of two, the walker and the friend, starting at Ashford.
/// </summary>
public class TravelTests
{
    [Fact]
    public void ACompanyIsBetweenPlacesWhileOnARouteAndArrivesWhenItsTravelDaysAreSpent()
    {
        var run = Run.Start(Scenario(walkerGoes: "brookend"), seed: 1);

        run.Step();
        Assert.Equal(new OnRoute("ashford-brookend", From: "ashford", To: "brookend", DaysTravelled: 1), Walkers(run).Position);

        run.Step();
        Assert.Equal(new AtPlace("brookend"), Walkers(run).Position);
        Assert.Equal(
            [
                "23 September 3018: the run starts.",
                "23 September 3018: The walkers set out from Ashford for Brookend.",
                "24 September 3018: The walkers arrive at Brookend.",
            ],
            run.Chronicle.Entries.Select(e => e.Text));
    }

    [Fact]
    public void ACompanyTakesTheQuickestWayToAPlaceFurtherOn()
    {
        var run = Run.Start(Scenario(walkerGoes: "coldwell"), seed: 1);

        Step(run, times: 3);

        Assert.Equal(new AtPlace("coldwell"), Walkers(run).Position);
        Assert.Equal(
            [
                "23 September 3018: The walkers set out from Ashford for Brookend.",
                "24 September 3018: The walkers arrive at Brookend.",
                "24 September 3018: The walkers set out from Brookend for Coldwell.",
                "25 September 3018: The walkers arrive at Coldwell.",
            ],
            run.Chronicle.Entries.Skip(1).Select(e => e.Text));
    }

    [Fact]
    public void WhatIsLeftOfADayAfterArrivingIsSpentOnTheNextRoute()
    {
        var run = Run.Start(Scenario(walkerGoes: "coldwell"), seed: 1);

        Step(run, times: 2);

        Assert.Equal(new OnRoute("brookend-coldwell", From: "brookend", To: "coldwell", DaysTravelled: 0.5m), Walkers(run).Position);
    }

    [Theory]
    [InlineData(2.0, "Dunmere")]
    [InlineData(0.5, "Brookend")]
    public void WhenMembersWantDifferentPlacesTheCompanyGoesWhereTheWeightedGoalsPointMost(double friendsWeight, string firstStop)
    {
        var run = Run.Start(Scenario(walkerGoes: "coldwell", friendGoes: "dunmere", friendsWeight: friendsWeight), seed: 1);

        run.Step();

        Assert.Equal($"23 September 3018: The walkers set out from Ashford for {firstStop}.", run.Chronicle.Entries[^1].Text);
    }

    [Fact]
    public void ACompanyStaysOnceItHasReachedItsGoal()
    {
        var run = Run.Start(Scenario(walkerGoes: "brookend"), seed: 1);

        Step(run, times: 5);

        Assert.Equal(new AtPlace("brookend"), Walkers(run).Position);
        Assert.Equal(3, run.Chronicle.Entries.Count);
    }

    [Fact]
    public void TheRunEndsWhenTheNamedCharacterReachesTheNamedPlace()
    {
        var run = Run.Complete(Scenario(walkerGoes: "coldwell", ends: Reaches("walker", "coldwell")), seed: 1);

        Assert.Equal("reached", run.EndedBy);
        Assert.Equal(2, run.Tick);
        Assert.Equal(
            [
                new ChronicleEntry(2, "25 September 3018", "25 September 3018: The walkers arrive at Coldwell."),
                new ChronicleEntry(2, "25 September 3018", "25 September 3018: The walker has reached Coldwell."),
            ],
            run.Chronicle.Entries.TakeLast(2));
    }

    [Fact]
    public void ACharacterWhoPassesThroughThePlaceDuringATickHasReachedIt()
    {
        var run = Run.Complete(Scenario(walkerGoes: "coldwell", ends: Reaches("friend", "brookend")), seed: 1);

        Assert.Equal(("reached", 1), (run.EndedBy, run.Tick));
        Assert.Equal("24 September 3018: The friend has reached Brookend.", run.Chronicle.Entries[^1].Text);
    }

    [Fact]
    public void AnotherCharactersArrivalDoesNotCount()
    {
        var run = Run.Complete(Scenario(walkerGoes: "coldwell", ends: Reaches("loner", "coldwell"), withLoner: true), seed: 1);

        Assert.Equal("deadline", run.EndedBy);
    }

    private static string Reaches(string character, string place) => TestScenario.Reaches(character, place) + ",";

    private static void Step(Run run, int times)
    {
        for (int i = 0; i < times; i++)
        {
            run.Step();
        }
    }

    private static Company Walkers(Run run) => Assert.Single(run.Companies, c => c.Id == "walkers");

    private static Scenario Scenario(
        string walkerGoes, string? friendGoes = null, double friendsWeight = 1, string ends = "", bool withLoner = false) =>
        TestScenario.Load(TestScenario.TravelJson(walkerGoes, friendGoes, friendsWeight, ends, withLoner), TestScenario.TravelMap);
}
