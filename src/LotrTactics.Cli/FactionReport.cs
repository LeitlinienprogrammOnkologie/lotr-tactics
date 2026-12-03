using System.Globalization;
using LotrTactics.Core.Factions;
using LotrTactics.Core.Runs;

namespace LotrTactics.Cli;

/// <summary>
/// Where the factions stood when a run ended (design §5): one line per faction the scenario gives a leader, or whose
/// disposition moved (<see cref="Run.DispositionMoved"/>), in faction order, after a blank line. Each has the faction's
/// disposition, its side and who leads it, or that no one does. A faction's view has only that faction's own line; with
/// none to write, nothing is written. A side is printed by its name, as "good side", and being on no side as "neutral".
/// With two sides hostile to each other, the disposition is one number; otherwise it is one toward each side.
/// </summary>
internal static class FactionReport
{
    /// <param name="faction">The id of the faction whose view this is, or null for the true one.</param>
    public static void Write(Run run, string? faction, TextWriter output)
    {
        var factions = run.Scenario.Factions
            .Where(f => faction is null || string.Equals(f.Id, faction, StringComparison.Ordinal))
            .Where(f => f.Leader is not null || run.DispositionMoved(f.Id))
            .ToList();
        if (factions.Count == 0)
        {
            return;
        }

        output.Write("\n");
        foreach (var f in factions)
        {
            string leader = run.LeaderOf(f.Id) is { } id ? $"led by {run.Scenario.Character(id).Name}" : "no leader";
            output.Write($"{f.Name}: disposition {DispositionOf(run, f.Id)}, {SideOf(run.SideOfFaction(f.Id))}, {leader}.\n");
        }
    }

    /// <summary>
    /// The faction's disposition: with exactly two sides, hostile to each other now, the one number toward the first,
    /// as "64", if toward the second it is its negative, as it is unless it moved while the two were at peace; otherwise
    /// toward each side, in declaration order, by the
    /// side's name, as "64 toward the Sun, 0 toward the Moon, -64 toward the Storm".
    /// </summary>
    private static string DispositionOf(Run run, string faction)
    {
        var declared = run.Scenario.Sides.Declared;
        if (declared is [var first, var second]
            && run.AreHostile(first, second)
            && run.DispositionOf(faction, second) == -run.DispositionOf(faction, first))
        {
            return run.DispositionOf(faction, first).ToString(CultureInfo.InvariantCulture);
        }

        return string.Join(", ", declared.Select(side => string.Create(CultureInfo.InvariantCulture, $"{run.DispositionOf(faction, side)} toward {side.Name}")));
    }

    private static string SideOf(Side side) => side.IsNeutral ? "neutral" : $"{side.Name} side";
}
