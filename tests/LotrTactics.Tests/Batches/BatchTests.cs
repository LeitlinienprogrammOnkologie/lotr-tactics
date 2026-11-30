using System.Globalization;
using LotrTactics.Core.Batches;
using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Scenarios;

namespace LotrTactics.Tests.Batches;

/// <summary>
/// Batch runs (design §12): one scenario played across a range of seeds, tallied into a report of how often each anchor
/// fired and how the runs ended. The scenarios are on <see cref="TestScenario.TravelMap"/>, where the walkers stay at
/// Ashford unless an anchor moves the walker, and the run ends when the walker reaches Coldwell or on 30 October 3018.
/// </summary>
public class BatchTests
{
    /// <summary>Holds from the first day of the run, so an anchor with only this precondition rolls on tick 0.</summary>
    private const string FromTheStart = """{ "kind": "dateWindow", "from": "23 September 3018" }""";

    [Fact]
    public void TheReportCountsTheRunsInWhichEachAnchorRolledAndFiredInScenarioOrder()
    {
        var scenario = Scenario(
            Anchor("certain", 1, FromTheStart),
            Anchor("impossible", 0, FromTheStart),
            Anchor("unreachable", 1, """{ "kind": "atPlace", "characters": ["walker"], "place": "dunmere" }"""));

        var report = Batch.Complete(scenario, new SeedRange(First: 1, Count: 200));

        Assert.Equal(
            [
                new AnchorTally("certain", "The certain", Rolled: 200, Fired: 200),
                new AnchorTally("impossible", "The impossible", Rolled: 200, Fired: 0),
                new AnchorTally("unreachable", "The unreachable", Rolled: 0, Fired: 0),
            ],
            report.Anchors);
    }

    [Fact]
    public void TheReportCountsTheRunsThatEndedOnEachEndConditionInScenarioOrder()
    {
        var report = Batch.Complete(Lift(0.5), new SeedRange(First: 1, Count: 200));

        int lifted = Assert.Single(report.Anchors).Fired;
        Assert.InRange(lifted, 80, 120);
        Assert.Equal(["reached", "deadline"], report.Endings.Select(e => e.Ending));
        Assert.Equal([lifted, 200 - lifted], report.Endings.Select(e => e.Runs));
    }

    [Fact]
    public void EachEndingNamesTheFirstSeedInTheRangeThatEndedOnItSoThatRunCanBeReplayed()
    {
        var scenario = Lift(0.5);
        var seeds = new SeedRange(First: 101, Count: 50);

        var report = Batch.Complete(scenario, seeds);

        var endedBy = seeds.InOrder().ToDictionary(seed => seed, seed => Run.Complete(scenario, seed).EndedBy);
        Assert.All(report.Endings, ending => Assert.Equal(
            seeds.InOrder().First(seed => endedBy[seed] == ending.Ending),
            ending.FirstSeed));
    }

    [Fact]
    public void AnEndingNoRunEndedOnHasNoFirstSeed()
    {
        var report = Batch.Complete(Lift(1), new SeedRange(First: 5, Count: 10));

        Assert.Equal([new EndingTally("reached", Runs: 10, FirstSeed: 5), new EndingTally("deadline", Runs: 0, FirstSeed: null)], report.Endings);
    }

    [Fact]
    public void RunsThatEndedSomeOtherWayThanTheScenariosEndConditionsAreListedAfterThem()
    {
        // Stands in for the ending rule (design §10), which ends runs without an end condition of the scenario's.
        var endingElsewhere = Lift(1) with
        {
            EndConditions = [.. Lift(1).EndConditions.Select(c => c is ReachesEndCondition r ? r with { Id = "elsewhere" } : c)],
        };

        var report = Batch.Complete(Lift(1), new SeedRange(First: 3, Count: 4), seed => Run.Complete(endingElsewhere, seed));

        Assert.Equal(
            [
                new EndingTally("reached", Runs: 0, FirstSeed: null),
                new EndingTally("deadline", Runs: 0, FirstSeed: null),
                new EndingTally("elsewhere", Runs: 4, FirstSeed: 3),
            ],
            report.Endings);
    }

    [Fact]
    public void ABatchCanPlayEachRunItsOwnWayAndPlaysThemInSeedOrder()
    {
        var certain = Lift(1);
        var played = new List<ulong>();

        var report = Batch.Complete(Lift(0), new SeedRange(First: 7, Count: 5), seed =>
        {
            played.Add(seed);
            return Run.Complete(certain, seed);
        });

        Assert.Equal([7UL, 8, 9, 10, 11], played);
        Assert.Equal([new AnchorTally("lift", "The lift", Rolled: 5, Fired: 5)], report.Anchors);
    }

    [Fact]
    public void ARunPlayedItsOwnWayMustBeTheFinishedRunOfItsSeed()
    {
        var scenario = Lift(0.5);
        var seeds = new SeedRange(First: 1, Count: 3);

        Assert.Throws<InvalidOperationException>(() => Batch.Complete(scenario, seeds, seed => Run.Start(scenario, seed)));
        Assert.Throws<InvalidOperationException>(() => Batch.Complete(scenario, seeds, seed => Run.Complete(scenario, seed + 1)));
    }

    /// <summary>
    /// A scenario whose anchor "lift" rolls on the first day. If it fires, it puts the walker at Coldwell and the run
    /// ends "reached" that day. If not, the walkers wait at Ashford until the run ends on the "deadline".
    /// </summary>
    private static Scenario Lift(double probability) =>
        Scenario(Anchor("lift", probability, FromTheStart, """{ "kind": "moveCharacter", "character": "walker", "place": "coldwell" }"""));

    /// <summary>A scenario on the travel map where nobody has a goal, with <paramref name="anchors"/>.</summary>
    private static Scenario Scenario(params string[] anchors) =>
        TestScenario.Load(
            TestScenario.WithAnchors(
                TestScenario.TravelJson(walkerGoes: null, ends: TestScenario.Reaches("walker", "coldwell") + ","),
                anchors),
            TestScenario.TravelMap);

    private static string Anchor(string id, double probability, string preconditions, string effects = "") =>
        $$"""
        {
          "id": "{{id}}",
          "name": "The {{id}}",
          "probability": {{probability.ToString(CultureInfo.InvariantCulture)}},
          "preconditions": [ {{preconditions}} ],
          "effects": [ {{effects}} ],
          "template": "{date}: {{id}} fires."
        }
        """;
}
