using LotrTactics.Core.Chronicles;
using LotrTactics.Core.Factions;

namespace LotrTactics.Core.Runs;

/// <summary>Factions' dispositions and sides in a run, and their changes of side (design §5).</summary>
public sealed partial class Run
{
    private readonly FactionDispositions _dispositions;

    /// <summary>Every change of a faction's side so far, in the order they happened.</summary>
    public IReadOnlyList<SideChange> SideChanges => _dispositions.Changes;

    /// <summary>The disposition <paramref name="faction"/> has now, from -100 (evil) to +100 (good).</summary>
    /// <exception cref="KeyNotFoundException">The scenario has no faction with this id.</exception>
    public int DispositionOf(string faction) => _dispositions.DispositionOf(faction);

    /// <summary>The side <paramref name="faction"/> is on now.</summary>
    /// <exception cref="KeyNotFoundException">The scenario has no faction with this id.</exception>
    public Side SideOfFaction(string faction) => _dispositions.SideOf(faction);

    /// <summary>
    /// Writes a faction changing side: joining the good or the evil side, or falling back to neutral. Sides are open to
    /// see, so it is known to every faction.
    /// </summary>
    private void Write(SideChange change)
    {
        var template = change.To switch
        {
            Side.Good => Scenario.Templates.JoinsGood!,
            Side.Evil => Scenario.Templates.JoinsEvil!,
            _ => Scenario.Templates.FallsBackToNeutral!,
        };
        Write(template, EveryFaction, (ChronicleSlots.Faction, Scenario.Faction(change.Faction).Name));
    }
}
