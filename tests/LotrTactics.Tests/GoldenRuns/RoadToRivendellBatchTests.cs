using LotrTactics.Core.Batches;
using LotrTactics.Core.Scenarios;

namespace LotrTactics.Tests.GoldenRuns;

/// <summary>Batch runs of the milestone-1 scenario, tests/LotrTactics.Tests/Fixtures/road-to-rivendell/scenarios/road-to-rivendell.json (design §12).</summary>
public class RoadToRivendellBatchTests
{
    [Fact]
    public void TheSameSeedRangeAlwaysGivesTheSameReport()
    {
        var seeds = new SeedRange(First: 1, Count: 1000);

        string first = Batch.Complete(ScenarioFile.Load(RoadToRivendellTests.ScenarioPath), seeds).ToText();
        string second = Batch.Complete(ScenarioFile.Load(RoadToRivendellTests.ScenarioPath), seeds).ToText();

        Assert.Equal(first, second);
    }

    [Fact]
    public void TheReportCoversEveryAnchorAndEndConditionOfTheScenario()
    {
        var scenario = ScenarioFile.Load(RoadToRivendellTests.ScenarioPath);

        var report = Batch.Complete(scenario, new SeedRange(First: 1, Count: 1000));

        Assert.Equal(scenario.Anchors.Select(a => a.Id), report.Anchors.Select(a => a.Anchor));
        Assert.Equal(scenario.EndConditions.Select(c => c.Id), report.Endings.Take(scenario.EndConditions.Count).Select(e => e.Ending));
        Assert.Equal(1000, report.Endings.Sum(e => e.Runs));
    }
}
