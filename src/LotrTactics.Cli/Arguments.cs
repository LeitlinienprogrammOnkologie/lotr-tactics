using LotrTactics.Core.Placements;

namespace LotrTactics.Cli;

/// <summary>An option of a command that takes a value, such as <c>--seed 3</c>.</summary>
/// <param name="Needs">What the value must be, for the message when it is missing or wrong, such as "a whole number".</param>
/// <param name="Read">Reads the value, and says whether it was what the option needs.</param>
internal sealed record Option(string Needs, Func<string, bool> Read);

/// <summary>An option of a command that takes no value, such as <c>--aftermath</c>.</summary>
/// <param name="Set">Notes that it was given.</param>
internal sealed record Flag(Action Set);

/// <summary>
/// Reads the arguments of a command that runs a scenario: one scenario file, Fate's options (<see cref="FateOptions"/>),
/// and the command's own options, each followed by its value, and flags, in any order.
/// </summary>
internal static class Arguments
{
    /// <param name="command">The command's name, for messages.</param>
    /// <param name="options">The command's own options, by name.</param>
    /// <param name="fate">Where Fate's placements and withdrawals go, in the order they are given.</param>
    /// <param name="scenarioPath">The scenario file, once they have been read.</param>
    /// <param name="flags">The command's own flags, by name, if it has any.</param>
    /// <returns>Null if the arguments were read, or what is wrong with them.</returns>
    public static string? Read(
        string command,
        IReadOnlyList<string> args,
        IReadOnlyDictionary<string, Option> options,
        List<FateInput> fate,
        out string? scenarioPath,
        IReadOnlyDictionary<string, Flag>? flags = null)
    {
        scenarioPath = null;
        for (int i = 0; i < args.Count; i++)
        {
            if (FateOptions.IsFateOption(args[i]))
            {
                if (FateOptions.Read(args, ref i, fate) is { } problem)
                {
                    return problem;
                }
            }
            else if (options.TryGetValue(args[i], out var option))
            {
                if (i + 1 == args.Count || !option.Read(args[i + 1]))
                {
                    return $"{args[i]} needs {option.Needs}.";
                }

                i++;
            }
            else if (flags is not null && flags.TryGetValue(args[i], out var flag))
            {
                flag.Set();
            }
            else if (args[i].StartsWith('-'))
            {
                return $"Unknown option '{args[i]}'.";
            }
            else if (scenarioPath is null)
            {
                scenarioPath = args[i];
            }
            else
            {
                return $"Unexpected argument '{args[i]}': {command} takes one scenario file.";
            }
        }

        return scenarioPath is null ? $"{command} needs a scenario file." : null;
    }
}
