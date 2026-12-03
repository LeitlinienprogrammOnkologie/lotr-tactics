using LotrTactics.Core.Chronicles;
using LotrTactics.Core.Factions;

namespace LotrTactics.Core.Runs;

/// <summary>Factions' dispositions and sides in a run, and their changes of side (design §5).</summary>
public sealed partial class Run
{
    private readonly FactionDispositions _dispositions;

    /// <summary>Every change of a faction's side so far, in the order they happened.</summary>
    public IReadOnlyList<SideChange> SideChanges => _dispositions.Changes;

    /// <summary>The dispositions <paramref name="faction"/> has now toward each side, each from -100 to +100.</summary>
    /// <exception cref="KeyNotFoundException">The scenario has no faction with this id.</exception>
    public Dispositions DispositionsOf(string faction) => _dispositions.DispositionsOf(faction);

    /// <summary>The disposition <paramref name="faction"/> has now toward <paramref name="side"/>, from -100 to +100.</summary>
    /// <exception cref="KeyNotFoundException">The scenario has no faction with this id.</exception>
    public int DispositionOf(string faction, Side side) => DispositionsOf(faction).Toward(side);

    /// <summary>
    /// The disposition <paramref name="faction"/> has now toward the scenario's first side, from -100 to +100: in a
    /// scenario with two sides hostile to each other, the one number that says where it stands, as the reports print it.
    /// </summary>
    /// <exception cref="KeyNotFoundException">The scenario has no faction with this id.</exception>
    public int DispositionOf(string faction) => Scenario.Sides.Declared is [var first, ..] ? DispositionOf(faction, first) : 0;

    /// <summary>The side <paramref name="faction"/> is on now.</summary>
    /// <exception cref="KeyNotFoundException">The scenario has no faction with this id.</exception>
    public Side SideOfFaction(string faction) => _dispositions.SideOf(faction);

    /// <summary>Whether <paramref name="side"/> and <paramref name="other"/> are hostile to each other now. Neutral is hostile to no one.</summary>
    public bool AreHostile(Side side, Side other) => _work.Uncounted(() => _dispositions.AreHostile(side, other));

    /// <summary>The sides hostile to <paramref name="side"/> now, in the order the scenario declares them.</summary>
    public IReadOnlyList<Side> HostileTo(Side side) => _work.Uncounted(() => _dispositions.HostileTo(side));

    /// <summary>
    /// The pairs of sides hostile to each other now: those the scenario declares, in its order, as anchors have left
    /// them, then those anchors have made hostile, in the order they did.
    /// </summary>
    public IReadOnlyList<HostilePair> Hostility => _dispositions.Hostility;

    /// <summary>Every change of hostility between two sides so far, in the order they happened.</summary>
    public IReadOnlyList<HostilityChange> HostilityChanges => _dispositions.HostilityChanges;

    /// <summary>
    /// Writes a faction changing side: joining a side, by that side's own template, or falling back to neutral. Sides are
    /// open to see, so it is known to every faction.
    /// </summary>
    private void Write(SideChange change)
    {
        var template = change.To.IsNeutral ? Scenario.Templates.FallsBackToNeutral! : Scenario.Templates.Joins[change.To.Id];
        Write(template, EveryFaction, (ChronicleSlots.Faction, Scenario.Faction(change.Faction).Name));
    }

    /// <summary>
    /// Writes two sides becoming hostile to each other, or making peace, named in the order the change names them.
    /// Hostility is open to see, so it is known to every faction.
    /// </summary>
    private void Write(HostilityChange change)
    {
        var template = change.Hostile ? Scenario.Templates.BecomeHostile! : Scenario.Templates.MakePeace!;
        Write(template, EveryFaction, (ChronicleSlots.Side, change.First.Name), (ChronicleSlots.OtherSide, change.Second.Name));
    }
}
