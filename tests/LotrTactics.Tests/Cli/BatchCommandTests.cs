using LotrTactics.Cli;
using LotrTactics.Core.Batches;
using LotrTactics.Core.Placements;
using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.GoldenRuns;

namespace LotrTactics.Tests.Cli;

public class BatchCommandTests
{
    private static string ScenarioPath => RoadToRivendellTests.ScenarioPath;

    [Fact]
    public void BatchPrintsTheReportOfTheScenarioOverTheSeedRange()
    {
        var (exit, output, error) = Invoke("batch", ScenarioPath, "--runs", "50", "--first-seed", "11");

        Assert.Equal(Program.Success, exit);
        Assert.Equal(Batch.Complete(ScenarioFile.Load(ScenarioPath), new SeedRange(First: 11, Count: 50)).ToText(), output);
        Assert.Empty(error);
    }

    [Fact]
    public void ABatchIsAThousandRunsFromSeedOneUnlessToldOtherwise()
    {
        var (_, output, _) = Invoke("batch", ScenarioPath);

        Assert.Equal(Invoke("batch", ScenarioPath, "--runs", "1000", "--first-seed", "1").Output, output);
        Assert.EndsWith(": 1000 runs, seeds 1 to 1000", output.Split('\n')[0], StringComparison.Ordinal);
    }

    [Fact]
    public void TheUsageDescribesTheBatchCommand()
    {
        Assert.Contains("batch <scenario.json> [--runs <n>] [--first-seed <n>]", Invoke().Output, StringComparison.Ordinal);
    }

    [Fact]
    public void ABatchTakesTheSameFateOptionsAsARunAndMakesThemInEveryRun()
    {
        // Design §12: batch runs are how anchor probabilities get tuned, so Fate's placements and withdrawals work in them
        // as in a single run.
        var scenario = ScenarioFile.Load(ScenarioPath);
        FateInput[] fate = [new Placement("ford-of-bruinen", -50, Tick: 0), new Placement("weathertop", +20, Tick: 3), new Withdrawal("weathertop", Tick: 4)];

        var (exit, output, error) = Invoke(
            "batch", ScenarioPath, "--runs", "40", "--place", "ford-of-bruinen:-50", "--place", "weathertop:+20@3", "--withdraw", "weathertop@4");

        Assert.Equal((Program.Success, ""), (exit, error));
        var seeds = new SeedRange(First: 1, Count: 40);
        Assert.Equal(Batch.Complete(scenario, seeds, seed => Run.Complete(scenario, seed, fate)).ToText(), output);
        Assert.NotEqual(Batch.Complete(scenario, seeds).ToText(), output);
    }

    [Fact]
    public void TheUsageDescribesTheFateOptionsOfTheBatchCommand()
    {
        string usage = Invoke().Output;

        Assert.Contains(
            "batch <scenario.json> [--runs <n>] [--first-seed <n>]\n      [--place <anchor>:<shift>[@<tick>]]... [--withdraw <anchor>@<tick>]...",
            usage.ReplaceLineEndings("\n"),
            StringComparison.Ordinal);
    }

    [Fact]
    public void ABatchPlacementTheScenarioCannotTakeIsRejectedWithTheReason()
    {
        var (exit, output, error) = Invoke("batch", ScenarioPath, "--runs", "5", "--place", "eagles-come:+50@2");

        Assert.Equal(Program.PlacementError, exit);
        Assert.Empty(output);
        Assert.Contains("'eagles-come' is not one of the scenario's anchors", error, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("batch")]
    [InlineData("batch", "{scenario}", "--runs")]
    [InlineData("batch", "{scenario}", "--runs", "0")]
    [InlineData("batch", "{scenario}", "--runs", "-5")]
    [InlineData("batch", "{scenario}", "--runs", "many")]
    [InlineData("batch", "{scenario}", "--runs", "3000000000")]
    [InlineData("batch", "{scenario}", "--first-seed")]
    [InlineData("batch", "{scenario}", "--first-seed", "-1")]
    [InlineData("batch", "{scenario}", "--first-seed", "18446744073709551615", "--runs", "2")]
    [InlineData("batch", "{scenario}", "--processes")]
    [InlineData("batch", "{scenario}", "--processes", "0")]
    [InlineData("batch", "{scenario}", "--processes", "-2")]
    [InlineData("batch", "{scenario}", "--processes", "all")]
    [InlineData("batch", "{scenario}", "--seed", "1")]
    [InlineData("batch", "{scenario}", "{scenario}")]
    [InlineData("batch", "{scenario}", "--place", "weathertop:20")]
    [InlineData("batch", "{scenario}", "--withdraw", "weathertop")]
    public void MalformedArgumentsFailWithUsageOnStandardError(params string[] args)
    {
        var (exit, output, error) = Invoke(args.Select(a => a == "{scenario}" ? ScenarioPath : a).ToArray());

        Assert.Equal(Program.UsageError, exit);
        Assert.Empty(output);
        Assert.Contains("Usage: lotr-tactics", error, StringComparison.Ordinal);
    }

    [Fact]
    public void AScenarioThatCannotBeLoadedFailsWithTheReason()
    {
        var (exit, output, error) = Invoke("batch", "no-such-scenario.json");

        Assert.Equal(Program.ScenarioError, exit);
        Assert.Empty(output);
        Assert.Contains("no-such-scenario.json", error, StringComparison.Ordinal);
    }

    private static (int Exit, string Output, string Error) Invoke(params string[] args)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        int exit = Program.Run(args, output, error);
        return (exit, output.ToString(), error.ToString());
    }
}
