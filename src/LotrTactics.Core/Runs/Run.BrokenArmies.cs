using LotrTactics.Core.Armies;
using LotrTactics.Core.Chronicles;
using LotrTactics.Core.Maps;
using LotrTactics.Core.Factions;
using LotrTactics.Core.Scenarios;

namespace LotrTactics.Core.Runs;

/// <summary>How an army was broken (design §9): in a battle, or taken out of the run by an anchor.</summary>
public enum Broken
{
    /// <summary>Its morale broke in a battle, and it retreated along a route. It is still in the run.</summary>
    Retreated,

    /// <summary>Its morale broke in a battle with nowhere to go, or fell below the rout threshold, and it left the run.</summary>
    Routed,

    /// <summary>It was brought to zero strength in a battle, and left the run.</summary>
    Destroyed,

    /// <summary>An anchor removed it (design §4), and it left the run. It was not broken by battle.</summary>
    Removed,
}

/// <summary>
/// <paramref name="Army"/>, of <paramref name="Faction"/>, was broken at <paramref name="Place"/> on
/// <paramref name="Tick"/>, as <paramref name="How"/> says, and stood at <paramref name="Strength"/> and
/// <paramref name="Morale"/> once it was. Plain data, so a run's broken armies can be written out (ADR-0004).
/// </summary>
/// <param name="Place">The place of the battle, or where an anchor removed the army; null if it was removed on a route.</param>
public sealed record BrokenArmy(string Army, string Faction, string? Place, Broken How, int Tick, int Strength, double Morale);

/// <summary>A run's armies broken in battle, and the end conditions on armies and owners (spec "End conditions").</summary>
public sealed partial class Run
{
    private readonly List<BrokenArmy> _brokenArmies = [];

    private readonly List<Army> _fielded = [];

    /// <summary>
    /// Every time an army retreated, routed or was destroyed in a battle, or was removed by an anchor, so far, in the order
    /// it happened.
    /// </summary>
    public IReadOnlyList<BrokenArmy> BrokenArmies => _brokenArmies;

    /// <summary>
    /// Every army the run has fielded, in the order it fielded them, each as it stood when it joined: the scenario's when
    /// the run started, then each one an anchor added, as it appeared. Those still in the run are in <see cref="Armies"/>.
    /// </summary>
    public IReadOnlyList<Army> FieldedArmies => _fielded;

    /// <summary>Records an army broken in <paramref name="happened"/>, if it tells of one.</summary>
    private void NoteBroken(BattleEvent happened)
    {
        var (army, how) = happened switch
        {
            ArmyRetreated retreated => (retreated.Army, Broken.Retreated),
            ArmyRouted routed => (routed.Army, Broken.Routed),
            ArmyDestroyed destroyed => (destroyed.Army, Broken.Destroyed),
            _ => (null, default(Broken)),
        };
        if (army is not null)
        {
            _brokenArmies.Add(new BrokenArmy(army.Id, army.Faction, happened.Battle.Place, how, Tick, army.Strength, army.Morale));
        }
    }

    /// <summary>Records <paramref name="army"/>, as it stood, removed by an anchor.</summary>
    private void NoteRemoved(Army army) =>
        _brokenArmies.Add(new BrokenArmy(army.Id, army.Faction, (army.Position as AtPlace)?.Place, Broken.Removed, Tick, army.Strength, army.Morale));

    /// <summary>Whether the faction <paramref name="condition"/> names has fielded armies, and none of them remain.</summary>
    private bool AreBroken(ArmiesBrokenEndCondition condition) =>
        _fielded.Exists(a => string.Equals(a.Faction, condition.Faction, StringComparison.Ordinal)) && !_armies.Exists(a => string.Equals(a.Faction, condition.Faction, StringComparison.Ordinal));

    /// <summary>Whether the place <paramref name="condition"/> names is owned by its faction, or by a faction on its side.</summary>
    private bool IsOwnedBy(OwnedByEndCondition condition) => _owners.IsOwnedBy(condition.Place, condition.Faction, condition.Side);

    /// <summary>Writes the closing entry of a run that ended with a place owned by a faction or side. Every faction knows it.</summary>
    private void WriteEnd(OwnedByEndCondition condition)
    {
        string owner = _owners.Of(condition.Place)!;
        Write(
            condition.Template,
            EveryFaction,
            (ChronicleSlots.Place, Scenario.Map.Place(condition.Place).Name),
            (ChronicleSlots.Faction, Scenario.Factions.First(f => string.Equals(f.Id, owner, StringComparison.Ordinal)).Name));
    }

    /// <summary>Writes the closing entry of a run that ended with a faction's armies all gone. Every faction knows it.</summary>
    private void WriteEnd(ArmiesBrokenEndCondition condition) =>
        Write(
            condition.Template,
            EveryFaction,
            (ChronicleSlots.Faction, Scenario.Factions.First(f => string.Equals(f.Id, condition.Faction, StringComparison.Ordinal)).Name));
}
