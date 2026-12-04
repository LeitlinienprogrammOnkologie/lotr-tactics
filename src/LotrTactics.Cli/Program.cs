using System.Globalization;
using System.Text;
using LotrTactics.Core.Placements;
using LotrTactics.Core.Scenarios;
using ScenarioRun = LotrTactics.Core.Runs.Run;

namespace LotrTactics.Cli;

public static partial class Program
{
    public const int Success = 0;
    public const int ScenarioError = 1;
    public const int UsageError = 2;
    public const int PlacementError = 3;

    /// <summary>A process with a block of a batch's seeds met an error in the engine (<see cref="BatchProcesses"/>).</summary>
    public const int BlockError = 4;

    public const ulong DefaultSeed = 1;

    private const string Usage =
        """
        lotr-tactics: a strategy simulation of the War of the Ring that mostly plays itself.

        Usage: lotr-tactics [command]

        Commands:
          run <scenario.json> [--seed <n>] [--faction <id>]
              [--place <anchor>:<shift>[@<tick>]]... [--withdraw <anchor>@<tick>]...
                  Run the scenario once and print its chronicle. The seed is a whole number
                  from 0 up, and defaults to 1. The same scenario and seed always give the same run.
                  The chronicle is the true one, unless --faction names one of the scenario's
                  factions: then it is that faction's view, with only the entries it knows about.
                  As Fate, --place moves an anchor's chance by a shift, a whole number with its sign, from
                  the tick given (0, the start, if left out). What the shift means is up to the price in the
                  scenario's "fate". With "costPer10Points", as in the slices, it is percentage points on any
                  anchor, such as some-anchor:-30@2. With "odds", it is whole fate points for or against a
                  hinge, such as some-hinge:+2@5. --withdraw takes back the placements on an anchor on a
                  tick, if it has not rolled yet. Percentage points come back in full. Of fate points on a
                  hinge, those placed that day come back, and of the rest the share that the scenario's
                  "fate.odds.withdrawal.returns" gives, rounded down.
                  A run with armies ends with each army's strength, morale and
                  place, or, for an army gone from the run, how it stood then and how, where and when it
                  left (only the faction's own armies in its view). Then each faction with a leader, or
                  whose disposition moved, has its disposition, side and leader (only the faction's own
                  line in its view), and a run with placements ends with an account of Fate's points.
                  With verdict conditions, the line after the chronicle is the run's verdict: the side
                  the war was decided for, what decided it and when, or none.
          batch <scenario.json> [--runs <n>] [--first-seed <n>]
              [--place <anchor>:<shift>[@<tick>]]... [--withdraw <anchor>@<tick>]...
              [--processes <n>] [--aftermath]
                  Run the scenario once for each of n seeds in a row, 1000 by default, starting from the
                  first seed, 1 by default. Print how often each anchor rolled and fired, and how many
                  runs ended each way: on each end condition, or by the ending rule, with a side
                  winning, a draw or undecided. Fate makes the placements and withdrawals in every
                  run, as for run. With verdict conditions, also print how many runs were decided by each,
                  and stop each run at its verdict, so that the counts are of the run up to then and it
                  has no ending, unless --aftermath plays it out to its ending. With armies, also print how many runs saw each place
                  change owner, and each army broken: retreat, rout or be destroyed in battle, or be
                  removed by an anchor, which is also counted apart. With faction leaders, or
                  dispositions that move, also print how many runs ended with each faction on each
                  side, saw it change side and saw its leader succeeded. With incidents, also print how many
                  runs saw each incident happen. --processes shares the seeds out over that many
                  processes, 1 by default, which is quicker on a machine with as many cores free. The same
                  seeds and placements always give the same report, with any number of processes. Each of
                  them is a batch given --block-of <id> with this one's process id, so that it hands its runs
                  over to this one as lines of JSON in place of a report. That option is for them alone,
                  not for use by hand.
          help    Print this usage. Also -h and --help, or no command at all.

        """;

    /// <summary>
    /// Runs the command line. Output redirected into a file or a pipe is written as UTF-8 without a byte order mark,
    /// whatever the console's code page, so names such as Théoden in a scenario's data reach the file unchanged.
    /// </summary>
    public static int Main(string[] args)
    {
        using var output = Console.IsOutputRedirected ? Utf8(Console.OpenStandardOutput()) : null;
        using var error = Console.IsErrorRedirected ? Utf8(Console.OpenStandardError()) : null;
        return Run(args, output ?? Console.Out, error ?? Console.Error);

        static StreamWriter Utf8(Stream stream) => new(stream, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false)) { AutoFlush = true };
    }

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

        if (args[0] == "batch")
        {
            return RunBatch(args.Skip(1).ToList(), output, error);
        }

        return Misused(error, $"Unknown command '{args[0]}'.");
    }

    private static int RunScenario(List<string> args, TextWriter output, TextWriter error)
    {
        string? faction = null;
        ulong seed = DefaultSeed;
        var fate = new List<FateInput>();
        var options = new Dictionary<string, Option>(StringComparer.Ordinal)
        {
            ["--seed"] = new("a whole number from 0 up", value => ulong.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out seed)),
            ["--faction"] = new("the id of one of the scenario's factions", value => !value.StartsWith('-') && (faction = value) is not null),
        };
        if (Arguments.Read("run", args, options, fate, out string? scenarioPath) is { } problem)
        {
            return Misused(error, problem);
        }

        Scenario scenario;
        try
        {
            scenario = ScenarioFile.Load(scenarioPath!);
        }
        catch (ScenarioException e)
        {
            error.WriteLine(e.Message);
            return ScenarioError;
        }

        if (faction is not null && !scenario.HasFaction(faction))
        {
            string factions = scenario.Factions.Count == 0 ? "none" : string.Join(", ", scenario.Factions.Select(f => f.Id));
            error.WriteLine($"The scenario has no faction '{faction}'. Its factions are: {factions}.");
            return UsageError;
        }

        ScenarioRun run;
        try
        {
            run = ScenarioRun.Complete(scenario, seed, fate);
        }
        catch (FateException e)
        {
            error.WriteLine(e.Message);
            return PlacementError;
        }

        output.Write(faction is null ? run.Chronicle.ToText() : run.Chronicle.ToText(faction));
        VerdictReport.Write(run, output);
        ArmyReport.Write(run, faction, output);
        FactionReport.Write(run, faction, output);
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
