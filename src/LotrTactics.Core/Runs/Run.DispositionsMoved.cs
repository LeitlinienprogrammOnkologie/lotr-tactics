namespace LotrTactics.Core.Runs;

/// <summary>Whether a faction's disposition has moved in a run (design §5), for reporting where the factions stood.</summary>
public sealed partial class Run
{
    /// <summary>
    /// Whether <paramref name="faction"/>'s disposition has moved in the run so far: it is no longer the one the faction
    /// started with, or the faction has changed side, even if its disposition has since come back.
    /// </summary>
    /// <exception cref="KeyNotFoundException">The scenario has no faction with this id.</exception>
    public bool DispositionMoved(string faction) =>
        DispositionOf(faction) != Scenario.Faction(faction).Disposition
        || SideChanges.Any(c => string.Equals(c.Faction, faction, StringComparison.Ordinal));
}
