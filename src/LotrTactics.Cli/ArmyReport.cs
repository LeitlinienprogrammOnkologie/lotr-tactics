using System.Globalization;
using LotrTactics.Core.Armies;
using LotrTactics.Core.Maps;
using LotrTactics.Core.Runs;

namespace LotrTactics.Cli;

/// <summary>
/// How the armies stood when a run ended (design §5, §9): one line per army the run fielded, in the order it fielded
/// them, after a blank line. An army still in the run has its strength, morale and place, or the route it was on. One
/// that left the run has its strength and morale when it left, and how, where and when it left: routed or destroyed in a
/// battle, or removed by an anchor. A faction's view has only that faction's own armies; with none to write, nothing is
/// written.
/// </summary>
internal static class ArmyReport
{
    /// <param name="faction">The id of the faction whose view this is, or null for the true one.</param>
    public static void Write(Run run, string? faction, TextWriter output)
    {
        var armies = run.FieldedArmies.Where(a => faction is null || string.Equals(a.Faction, faction, StringComparison.Ordinal)).ToList();
        if (armies.Count == 0)
        {
            return;
        }

        output.Write("\n");
        foreach (var fielded in armies)
        {
            string name = $"{fielded.Name} ({run.Scenario.Faction(fielded.Faction).Name})";
            output.Write(run.Armies.FirstOrDefault(a => string.Equals(a.Id, fielded.Id, StringComparison.Ordinal)) is { } army
                ? $"{name}: {Standing(army.Strength, army.Morale)}, {Where(run, army.Position)}.\n"
                : $"{name}: {Gone(run, run.BrokenArmies.Last(b => string.Equals(b.Army, fielded.Id, StringComparison.Ordinal)))}.\n");
        }
    }

    private static string Standing(int strength, double morale) =>
        $"strength {strength.ToString(CultureInfo.InvariantCulture)}, morale {morale.ToString("0.#", CultureInfo.InvariantCulture)}";

    private static string Where(Run run, Position position) =>
        position switch
        {
            AtPlace at => $"at {run.Scenario.Map.Place(at.Place).Name}",
            OnRoute on => $"on the way from {run.Scenario.Map.Place(on.From).Name} to {run.Scenario.Map.Place(on.To).Name}",
            _ => throw new NotSupportedException($"An army at a {position.GetType().Name} cannot be reported yet."),
        };

    /// <summary>How an army that left the run stood then, and how, where and when it left.</summary>
    private static string Gone(Run run, BrokenArmy gone)
    {
        string how = gone.How switch
        {
            Broken.Routed => "routed",
            Broken.Destroyed => "destroyed",
            Broken.Removed => "removed by an anchor",
            _ => throw new NotSupportedException($"An army that {gone.How} is still in the run."),
        };
        string where = gone.Place is { } place ? $" at {run.Scenario.Map.Place(place).Name}" : "";
        return $"{Standing(gone.Strength, gone.Morale)}, {how}{where} on {RunDates.DateOf(run, gone.Tick)}";
    }
}
