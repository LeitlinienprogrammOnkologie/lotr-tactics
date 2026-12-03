using LotrTactics.Cli;
using LotrTactics.Core.Placements;
using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;

namespace LotrTactics.Tests.GoldenRuns;

/// <summary>
/// The golden run of the milestone-1 scenario with fate placements (design §3, §15). A run is a pure function of its
/// scenario, seed and placements (ADR-0004). Fate puts 15 percentage points on Strider joining, takes them back the next
/// day, then lowers his chance by 10 just before the hobbits reach Bree, which is enough to keep him out at seed 1. The
/// last placement comes after the anchor rolls. The run and its inputs are defined in golden-runs.json. When a change
/// alters this run on purpose, regenerate the golden file with <c>lotr-tactics</c> and the run's
/// <see cref="GoldenRun.CliArguments"/>, and review the difference.
/// </summary>
public class FateGoldenRunTests
{
    private static GoldenRun Golden { get; } = GoldenRun.Named("road-to-rivendell.seed-1.placements.txt");

    [Fact]
    public void TheScenarioGivesFate12PointsAt1PointPer10PercentagePoints()
    {
        var scenario = ScenarioFile.Load(RoadToRivendellTests.ScenarioPath);

        Assert.Equal(new FateRules(Budget: 12, new PercentagePrice(CostPer10Points: 1)), scenario.Fate);
    }

    [Fact]
    public void TheGoldenRunWithPlacementsPinsTheChronicleAndFatesAccount()
    {
        using var output = new StringWriter();
        using var error = new StringWriter();

        int exit = Program.Run(Golden.CliArguments, output, error);

        Assert.Equal((Program.Success, ""), (exit, error.ToString()));
        Assert.Equal(Golden.Output, output.ToString());
    }

    [Fact]
    public void ARunWithPlacementsFromCodeGivesTheGoldenChronicle()
    {
        var run = Run.Complete(ScenarioFile.Load(Golden.ScenarioPath), Golden.Seed, Golden.Fate);

        Assert.Equal(Golden.Chronicle, run.Chronicle.ToText());
        Assert.NotEqual(RoadToRivendellTests.GoldenChronicle, run.Chronicle.ToText());
    }

    [Fact]
    public void TheSameScenarioSeedAndPlacementsAlwaysReproduceTheSameRun()
    {
        var scenario = ScenarioFile.Load(Golden.ScenarioPath);

        foreach (ulong seed in Enumerable.Range(1, 50).Select(s => (ulong)s))
        {
            var first = Run.Complete(scenario, seed, Golden.Fate);
            var second = Run.Complete(scenario, seed, Golden.Fate);

            Assert.Equal(first.Chronicle.ToText(), second.Chronicle.ToText());
            Assert.Equal(first.AnchorRolls, second.AnchorRolls);
            Assert.Equal(first.Fate.Placements, second.Fate.Placements);
        }
    }
}
