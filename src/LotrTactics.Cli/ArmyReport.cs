using System.Globalization;
using LotrTactics.Core.Maps;
using LotrTactics.Core.Runs;

namespace LotrTactics.Cli;

/// <summary>
/// How the armies stood when a run ended (design §5, §9): one line per army, in the run's order, with its strength,
/// morale and place, or the route it was on, after a blank line. A faction's view has only that faction's own armies;
/// with none to write, nothing is written.
/// </summary>
internal static class ArmyReport
{
    /// <param name="faction">The id of the faction whose view this is, or null for the true one.</param>
    public static void Write(Run run, string? faction, TextWriter output)
    {
        var armies = run.Armies.Where(a => faction is null || string.Equals(a.Faction, faction, StringComparison.Ordinal)).ToList();
        if (armies.Count == 0)
        {
            return;
        }

        var map = run.Scenario.Map;
        output.Write("\n");
        foreach (var army in armies)
        {
            string factionName = run.Scenario.Factions.Single(f => string.Equals(f.Id, army.Faction, StringComparison.Ordinal)).Name;
            string where = army.Position switch
            {
                AtPlace at => $"at {map.Place(at.Place).Name}",
                OnRoute on => $"on the way from {map.Place(on.From).Name} to {map.Place(on.To).Name}",
                _ => throw new NotSupportedException($"An army at a {army.Position.GetType().Name} cannot be reported yet."),
            };
            output.Write(
                $"{army.Name} ({factionName}): strength {army.Strength.ToString(CultureInfo.InvariantCulture)}, " +
                $"morale {army.Morale.ToString("0.#", CultureInfo.InvariantCulture)}, {where}.\n");
        }
    }
}
