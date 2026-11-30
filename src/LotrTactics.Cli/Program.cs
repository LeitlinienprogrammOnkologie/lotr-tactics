using System.Globalization;
using LotrTactics.Core.Placements;
using LotrTactics.Core.Scenarios;
using ScenarioRun = LotrTactics.Core.Runs.Run;

namespace LotrTactics.Cli;

public static class Program
{
    public const int Success = 0;
    public const int ScenarioError = 1;
    public const int UsageError = 2;
    public const int PlacementError = 3;

    public const ulong DefaultSeed = 1;

    private const string Usage =
        """
        lotr-tactics: a strategy simulation of the War of the Ring that mostly plays itself.

        Usage: lotr-tactics [command]

        Commands:
          run <scenario.json> [--seed <n>] [--place <anchor>:<shift>[@<tick>]]... [--withdraw <anchor>@<tick>]...
                  Run the scenario once and print its chronicle. The seed is a whole number
                  from 0 up, and defaults to 1. The same scenario and seed always give the same run.
                  As Fate, --place shifts an anchor's probability by a signed number of percentage
                  points, such as some-anchor:-30@2, from the tick given (0, the start, if left out),
                  and --withdraw takes back the placements on an anchor on a tick, refunding them if
                  it has not rolled yet. A run with placements ends with an account of Fate's points.
          help    Print this usage. Also -h and --help, or no command at all.

        """;

    public static int Main(string[] args) => Run(args, Console.Out, Console.Error);

    /// <summary>Runs the command in <paramref name="args"/>, writing to the given streams, and returns the exit code.</summary>
    public static int Run(IReadOnlyList<string> args, TextWriter output, TextWriter error)
    {
        ArgumentNullException.ThrowIfNull(args);
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(error);

        if (args.Count == 0 || args[0] is "help" or "-h" or "--help")
        {
            output.Write(Usage);
            return Success;
        }

        if (args[0] == "run")
        {
            return RunScenario(args.Skip(1).ToList(), output, error);
        }

        return Misused(error, $"Unknown command '{args[0]}'.");
    }

    private static int RunScenario(List<string> args, TextWriter output, TextWriter error)
    {
        string? scenarioPath = null;
        ulong seed = DefaultSeed;
        var fate = new List<FateInput>();
        for (int i = 0; i < args.Count; i++)
        {
            if (FateOptions.IsFateOption(args[i]))
            {
                if (FateOptions.Read(args, ref i, fate) is { } problem)
                {
                    return Misused(error, problem);
                }
            }
            else if (args[i] == "--seed")
            {
                if (i + 1 == args.Count || !ulong.TryParse(args[i + 1], NumberStyles.None, CultureInfo.InvariantCulture, out seed))
                {
                    return Misused(error, "--seed needs a whole number from 0 up.");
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
                return Misused(error, $"Unexpected argument '{args[i]}': run takes one scenario file.");
            }
        }

        if (scenarioPath is null)
        {
            return Misused(error, "run needs a scenario file.");
        }

        ScenarioRun run;
        try
        {
            run = ScenarioRun.Complete(ScenarioFile.Load(scenarioPath), seed, fate);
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

        output.Write(run.Chronicle.ToText());
        if (fate.Count > 0)
        {
            output.Write("\n");
            FateReport.Write(run, output);
        }

        return Success;
    }

    private static int Misused(TextWriter error, string problem)
    {
        error.WriteLine(problem);
        error.WriteLine();
        error.Write(Usage);
        return UsageError;
    }
}
