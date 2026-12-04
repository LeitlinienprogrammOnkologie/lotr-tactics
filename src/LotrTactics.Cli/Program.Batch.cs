using System.Globalization;
using LotrTactics.Core.Batches;
using LotrTactics.Core.Placements;
using LotrTactics.Core.Scenarios;
using ScenarioRun = LotrTactics.Core.Runs.Run;

namespace LotrTactics.Cli;

/// <summary>
/// The batch command: one scenario across a range of seeds, with the same fate placements in every run, reported as
/// anchor and ending tallies, for a scenario with verdict conditions, a tally of the verdicts, for a scenario with armies,
/// tallies of the places captured and the armies broken, and for a scenario where a faction has a leader or moves, a tally
/// of the sides (design §12). Each run stops at its verdict, if it gets one, unless --aftermath asks for the rest. The seeds
/// can be shared out over several processes (<see cref="BatchProcesses"/>), which the report does not depend on.
/// </summary>
public static partial class Program
{
    /// <summary>The number of runs in a batch unless --runs says otherwise: the speed check's 1,000 (design §15).</summary>
    public const int DefaultBatchRuns = 1000;

    private static int RunBatch(List<string> args, TextWriter output, TextWriter error)
    {
        int runs = DefaultBatchRuns;
        int processes = 1;
        int? blockOf = null;
        ulong firstSeed = DefaultSeed;
        bool aftermath = false;
        var fate = new List<FateInput>();
        var options = new Dictionary<string, Option>(StringComparer.Ordinal)
        {
            ["--runs"] = new(
                $"a whole number from 1 up to {int.MaxValue}",
                value => int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out runs) && runs >= 1),
            ["--first-seed"] = new("a whole number from 0 up", value => ulong.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out firstSeed)),
            ["--processes"] = new(
                $"a whole number from 1 up to {int.MaxValue}",
                value => int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out processes) && processes >= 1),
            [BatchProcesses.BlockOption] = new(
                "the id of the process whose batch it is",
                value => int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out int id) && (blockOf = id) is not null),
        };
        var flags = new Dictionary<string, Flag>(StringComparer.Ordinal) { ["--aftermath"] = new(() => aftermath = true) };
        if (Arguments.Read("batch", args, options, fate, out string? scenarioPath, flags) is { } problem)
        {
            return Misused(error, problem);
        }

        if ((ulong)(runs - 1) > ulong.MaxValue - firstSeed)
        {
            return Misused(error, $"{runs} runs from seed {firstSeed} would go beyond the largest seed, {ulong.MaxValue}.");
        }

        var seeds = new SeedRange(firstSeed, runs);
        try
        {
            var scenario = ScenarioFile.Load(scenarioPath!);
            var here = Batch.Play(seeds, seed => aftermath ? ScenarioRun.Complete(scenario, seed, fate) : ScenarioRun.CompleteToVerdict(scenario, seed, fate));
            if (blockOf is { } batchProcess)
            {
                BatchProcesses.HandOver(here, batchProcess, output);
                return Success;
            }

            var played = processes == 1 ? here : BatchProcesses.Play(args, seeds.InBlocks(processes));
            output.Write(Batch.Report(scenario, seeds, played).ToText());
            return Success;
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
        catch (BatchProcessException e)
        {
            error.Write(e.Message);
            return e.ExitCode;
        }
        catch (Exception e) when (blockOf is not null)
        {
            // A run that throws is an error in the engine, which a batch in one process does not catch. Here it is handed over
            // in full, and the process that started this one reports it with the seeds.
            error.WriteLine(e);
            return BlockError;
        }
    }
}
