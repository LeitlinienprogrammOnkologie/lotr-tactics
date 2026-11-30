namespace LotrTactics.Cli;

public static class Program
{
    public const int Success = 0;
    public const int UsageError = 2;

    private const string Usage =
        """
        lotr-tactics: a strategy simulation of the War of the Ring that mostly plays itself.

        Usage: lotr-tactics [command]

        Commands:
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

        error.WriteLine($"Unknown command '{args[0]}'.");
        error.WriteLine();
        error.Write(Usage);
        return UsageError;
    }
}
