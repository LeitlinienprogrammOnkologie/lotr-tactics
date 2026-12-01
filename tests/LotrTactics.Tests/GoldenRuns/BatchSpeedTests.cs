using System.Diagnostics;
using System.Globalization;
using LotrTactics.Cli;
using Xunit.Abstractions;

namespace LotrTactics.Tests.GoldenRuns;

/// <summary>
/// The batch-speed exit check (design §15): 1,000 runs of a milestone scenario finish in under a minute on the
/// development machine, so that tuning by batch runs stays practical. It times the batch command as someone tuning
/// would run it: loading the scenario, playing the runs one after another and writing the report.
/// </summary>
public class BatchSpeedTests(ITestOutputHelper output)
{
    private const int Runs = 1000;

    private static readonly TimeSpan Limit = TimeSpan.FromMinutes(1);

    [Fact]
    public void AThousandRunsOfTheScenarioFinishInUnderAMinute() => AThousandRunsFinishInUnderAMinute(RoadToRivendellTests.ScenarioPath);

    /// <summary>The same check for milestone 2's scenario, with its armies and battles (spec, user story 29).</summary>
    [Fact]
    public void AThousandRunsOfHelmsDeepFinishInUnderAMinute() => AThousandRunsFinishInUnderAMinute(HelmsDeep.ScenarioPath);

    /// <summary>The same check for milestone 3's scenario, with its swaying, leaders and domination (spec, user story 22).</summary>
    [Fact]
    public void AThousandRunsOfRohanAndTheEntsFinishInUnderAMinute() => AThousandRunsFinishInUnderAMinute(RohanAndTheEnts.ScenarioPath);

    private void AThousandRunsFinishInUnderAMinute(string scenarioPath)
    {
        using var report = new StringWriter();
        using var error = new StringWriter();
        int exit = -1;

        var elapsed = WallClockTime(() =>
            exit = Program.Run(["batch", scenarioPath, "--runs", Runs.ToString(CultureInfo.InvariantCulture)], report, error));

        output.WriteLine($"{Runs} runs of {scenarioPath} took {elapsed.TotalSeconds.ToString("0.000", CultureInfo.InvariantCulture)} s.");
        Assert.Equal(Program.Success, exit);
        Assert.Contains($": {Runs} runs, seeds 1 to {Runs}\n", report.ToString(), StringComparison.Ordinal);
        Assert.True(elapsed < Limit, $"{Runs} runs took {elapsed}, over the limit of {Limit}.");
    }

    /// <summary>How long <paramref name="action"/> takes by the wall clock.</summary>
    private static TimeSpan WallClockTime(Action action)
    {
        // Stopwatch is banned (RS0030) because timing must never reach the state of a run. Here it only measures a
        // batch from outside, in the test project, and nothing it measures goes back into the runs.
#pragma warning disable RS0030
        long start = Stopwatch.GetTimestamp();
        action();
        return Stopwatch.GetElapsedTime(start);
#pragma warning restore RS0030
    }
}
