using LotrTactics.Core.Batches;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Encounters;

namespace LotrTactics.Tests.Endings;

/// <summary>A batch report tallies the runs the ending rule ended under its own endings, after the scenario's end conditions.</summary>
public class EndingBatchTests
{
    [Fact]
    public void ABatchTalliesTheRunsTheStallRuleEndedAsUndecided()
    {
        // The walkers wait at Ashford and the riders at Coldwell, so they never meet, until the stall rule ends the run.
        var scenario = EndingScenario.Load(EndingScenario.Json(ridersAt: "coldwell"));

        var report = Batch.Complete(scenario, new SeedRange(First: 1, Count: 3));

        Assert.Equal([new EndingTally("deadline", Runs: 0, FirstSeed: null), new EndingTally(EndingRule.Undecided, Runs: 3, FirstSeed: 1)], report.Endings);
        Assert.Contains("\nundecided   3 (100.0%)   1\n", report.ToText(), StringComparison.Ordinal);
    }

    [Fact]
    public void ABatchTalliesTheSidesWinsAndDrawsUnderTheirOwnEndings()
    {
        // The walker and the rider, alone and evenly matched, nearly always spot each other and meet in an encounter, so either side can
        // fall, or both. A last stand lasts a day and the stall rule waits 5, so the runs are short.
        var scenario = EndingScenario.Load(EndingScenario.Json(
            walker: new Stats(Stealth: 1, Perception: 10),
            rider: new Stats(Stealth: 1, Perception: 10),
            lengths: "\"lastStandDays\": 1, \"stallDays\": 5,"));

        var report = Batch.Complete(scenario, new SeedRange(First: 1, Count: 200));

        Assert.Equal("deadline", report.Endings[0].Ending);
        Assert.Equal(0, report.Endings[0].Runs);
        Assert.Superset(
            new HashSet<string>([EndingRule.GoodWins, EndingRule.EvilWins, EndingRule.Draw]),
            report.Endings.Select(e => e.Ending).ToHashSet());
        Assert.Equal(200, report.Endings.Sum(e => e.Runs));
    }
}
