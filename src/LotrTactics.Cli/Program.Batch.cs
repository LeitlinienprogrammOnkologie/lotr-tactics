using System.Globalization;
using LotrTactics.Core.Batches;
using LotrTactics.Core.Placements;
using LotrTactics.Core.Scenarios;
using ScenarioRun = LotrTactics.Core.Runs.Run;

namespace LotrTactics.Cli;

/// <summary>
/// The batch command: one scenario across a range of seeds, with the same fate placements in every run, reported as
/// anchor and ending tallies, for a scenario with armies, tallies of the places captured and the armies broken, and for a
/// scenario where a faction has a leader or moves, a tally of the sides (design §12).
/// </summary>
public static partial class Program
{
    /// <summary>The number of runs in a batch unless --runs says otherwise: the speed check's 1,000 (design §15).</summary>
    public const int DefaultBatchRuns = 1000;

    private static int RunBatch(List<string> args, TextWriter output, TextWriter error)
    {
        int runs = DefaultBatchRuns;
        ulong firstSeed = DefaultSeed;
        var fate = new List<FateInput>();
        var options = new Dictionary<string, Option>(StringComparer.Ordinal)
        {
            ["--runs"] = new(
                $"a whole number from 1 up to {int.MaxValue}",
                value => int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out runs) && runs >= 1),
            ["--first-seed"] = new("a whole number from 0 up", value => ulong.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out firstSeed)),
        };
        if (Arguments.Read("batch", args, options, fate, out string? scenarioPath) is { } problem)
        {
            return Misused(error, problem);
        }

        if ((ulong)(runs - 1) > ulong.MaxValue - firstSeed)
        {
            return Misused(error, $"{runs} runs from seed {firstSeed} would go beyond the largest seed, {ulong.MaxValue}.");
        }

        BatchReport report;
        try
        {
            var scenario = ScenarioFile.Load(scenarioPath!);
            report = Batch.Complete(scenario, new SeedRange(firstSeed, runs), seed => ScenarioRun.Complete(scenario, seed, fate));
        }
        catch (ScenarioException e)
        {
            error.WriteLine(e.Message);
            return ScenarioError;
        }
        catch (FateException e)
        {
            error.WriteLine(e.Message);
            return PlacementError;
        }

        output.Write(report.ToText());
        return Success;
    }
}
