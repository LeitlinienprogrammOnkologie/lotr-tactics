using System.Globalization;
using LotrTactics.Core.Factions;
using LotrTactics.Core.Runs;

namespace LotrTactics.Cli;

/// <summary>
/// Where the factions stood when a run ended (design §5): one line per faction the scenario gives a leader, or whose
/// disposition moved (<see cref="Run.DispositionMoved"/>), in faction order, after a blank line. Each has the faction's
/// disposition, its side and who leads it, or that no one does. A faction's view has only that faction's own line; with
/// none to write, nothing is written.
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
            string disposition = run.DispositionOf(f.Id).ToString(CultureInfo.InvariantCulture);
            string leader = run.LeaderOf(f.Id) is { } id ? $"led by {run.Scenario.Character(id).Name}" : "no leader";
            output.Write($"{f.Name}: disposition {disposition}, {SideOf(run.SideOfFaction(f.Id))}, {leader}.\n");
        }
    }

    private static string SideOf(Side side) =>
        side switch
        {
            Side.Good => "good side",
            Side.Evil => "evil side",
            _ => "neutral",
        };
}
