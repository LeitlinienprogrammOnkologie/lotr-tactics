using System.Globalization;
using LotrTactics.Core.Batches;
using LotrTactics.Core.Scenarios;

namespace LotrTactics.Cli;

/// <summary>The batch command: one scenario across a range of seeds, reported as anchor and ending tallies (design §12).</summary>
public static partial class Program
{
    /// <summary>The number of runs in a batch unless --runs says otherwise: the speed check's 1,000 (design §15).</summary>
    public const int DefaultBatchRuns = 1000;

    private static int RunBatch(List<string> args, TextWriter output, TextWriter error)
    {
        string? scenarioPath = null;
        int runs = DefaultBatchRuns;
        ulong firstSeed = DefaultSeed;
        for (int i = 0; i < args.Count; i++)
        {
            if (args[i] == "--runs")
            {
                if (i + 1 == args.Count
                    || !int.TryParse(args[i + 1], NumberStyles.None, CultureInfo.InvariantCulture, out runs)
                    || runs < 1)
                {
                    return Misused(error, $"--runs needs a whole number from 1 up to {int.MaxValue}.");
                }

                i++;
            }
            else if (args[i] == "--first-seed")
            {
                if (i + 1 == args.Count || !ulong.TryParse(args[i + 1], NumberStyles.None, CultureInfo.InvariantCulture, out firstSeed))
                {
                    return Misused(error, "--first-seed needs a whole number from 0 up.");
                }

                i++;
            }
            else if (args[i].StartsWith('-'))
            {
                return Misused(error, $"Unknown option '{args[i]}'.");
            }
            else if (scenarioPath is null)
            {
                scenarioPath = args[i];
            }
            else
            {
                return Misused(error, $"Unexpected argument '{args[i]}': batch takes one scenario file.");
            }
        }

        if (scenarioPath is null)
        {
            return Misused(error, "batch needs a scenario file.");
        }

        if ((ulong)(runs - 1) > ulong.MaxValue - firstSeed)
        {
            return Misused(error, $"{runs} runs from seed {firstSeed} would go beyond the largest seed, {ulong.MaxValue}.");
        }

        BatchReport report;
        try
        {
            report = Batch.Complete(ScenarioFile.Load(scenarioPath), new SeedRange(firstSeed, runs));
        }
        catch (ScenarioException e)
        {
            error.WriteLine(e.Message);
            return ScenarioError;
        }

        output.Write(report.ToText());
        return Success;
    }
}
