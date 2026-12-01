namespace LotrTactics.Core.Runs;

/// <summary>A run's sway phase (design §8): what moves factions' dispositions at the end of each day.</summary>
public sealed partial class Run
{
    /// <summary>
    /// Settles the day's sway, once its battles, anchors, captures and successions are settled and before the end
    /// conditions, in a fixed order (design §8): first harm to the places factions care about (<see cref="Harm"/>). Each
    /// change of side it brings is written as it happens, known to every faction, and takes effect from the next day.
    /// </summary>
    private void SettleSway()
    {
        foreach (var (faction, by) in Harm.OneTick(Now, [.. _captures.Where(c => c.Tick == Tick)]))
        {
            Sway(faction, by);
        }
    }

    /// <summary>
    /// Moves <paramref name="faction"/>'s disposition by <paramref name="by"/> (<see cref="FactionDispositions.Shift"/>),
    /// unless it is fixed, and writes the change of side it brings, if any.
    /// </summary>
    private void Sway(string faction, int by)
    {
        if (_dispositions.Shift(faction, by, Tick) is { } change)
        {
            Write(change);
        }
    }
}
