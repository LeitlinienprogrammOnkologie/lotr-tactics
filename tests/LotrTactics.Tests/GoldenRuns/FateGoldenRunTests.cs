using LotrTactics.Cli;
using LotrTactics.Core.Placements;
using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Build;

namespace LotrTactics.Tests.GoldenRuns;

/// <summary>
/// The golden run of the milestone-1 scenario with fate placements (design §3, §15). A run is a pure function of its
/// scenario, seed and placements (ADR-0004). When a change alters this run on purpose, regenerate the golden file with
/// <c>lotr-tactics run data/scenarios/road-to-rivendell.json --seed 1</c> followed by <see cref="FateArgs"/>, and review
/// the difference.
/// </summary>
public class FateGoldenRunTests
{
    /// <summary>
    /// Fate puts 15 percentage points on Strider joining, takes them back the next day, then lowers his chance by 10 just
    /// before the hobbits reach Bree, which is enough to keep him out at seed 1. The last placement comes after the anchor rolls.
    /// </summary>
    public static readonly string[] FateArgs =
    [
        "--place", "strider-joins-at-bree:+15",
        "--withdraw", "strider-joins-at-bree@1",
        "--place", "strider-joins-at-bree:-10@3",
        "--place", "strider-joins-at-bree:+20@7",
    ];

    private static readonly FateInput[] Fate =
    [
        new Placement("strider-joins-at-bree", +15, Tick: 0),
        new Withdrawal("strider-joins-at-bree", Tick: 1),
        new Placement("strider-joins-at-bree", -10, Tick: 3),
        new Placement("strider-joins-at-bree", +20, Tick: 7),
    ];

    public static string GoldenPath { get; } =
        RepoPaths.At("tests", "LotrTactics.Tests", "GoldenRuns", "road-to-rivendell.seed-1.placements.txt");

    /// <summary>The golden output, with line endings as the CLI writes them whatever git did on checkout.</summary>
    private static string GoldenOutput => File.ReadAllText(GoldenPath).ReplaceLineEndings("\n");

    [Fact]
    public void TheScenarioGivesFate12PointsAt1PointPer10PercentagePoints()
    {
        var scenario = ScenarioFile.Load(RoadToRivendellTests.ScenarioPath);

        Assert.Equal(new FateRules(Budget: 12, CostPer10Points: 1), scenario.Fate);
    }

    [Fact]
    public void TheGoldenRunWithPlacementsPinsTheChronicleAndFatesAccount()
    {
        using var output = new StringWriter();
        using var error = new StringWriter();

        int exit = Program.Run(["run", RoadToRivendellTests.ScenarioPath, "--seed", "1", .. FateArgs], output, error);

        Assert.Equal((Program.Success, ""), (exit, error.ToString()));
        Assert.Equal(GoldenOutput, output.ToString());
    }

    [Fact]
    public void ARunWithPlacementsFromCodeGivesTheGoldenChronicle()
    {
        var run = Run.Complete(ScenarioFile.Load(RoadToRivendellTests.ScenarioPath), RoadToRivendellTests.GoldenSeed, Fate);

        Assert.Equal(GoldenOutput[..(GoldenOutput.IndexOf("\n\n", StringComparison.Ordinal) + 1)], run.Chronicle.ToText());
        Assert.NotEqual(RoadToRivendellTests.GoldenChronicle, run.Chronicle.ToText());
    }

    [Fact]
    public void TheSameScenarioSeedAndPlacementsAlwaysReproduceTheSameRun()
    {
        var scenario = ScenarioFile.Load(RoadToRivendellTests.ScenarioPath);

        foreach (ulong seed in Enumerable.Range(1, 50).Select(s => (ulong)s))
        {
            var first = Run.Complete(scenario, seed, Fate);
            var second = Run.Complete(scenario, seed, Fate);

            Assert.Equal(first.Chronicle.ToText(), second.Chronicle.ToText());
            Assert.Equal(first.AnchorRolls, second.AnchorRolls);
            Assert.Equal(first.Fate.Placements, second.Fate.Placements);
        }
    }
}
