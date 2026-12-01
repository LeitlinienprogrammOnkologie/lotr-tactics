using LotrTactics.Core.Chronicles;
using LotrTactics.Core.Factions;
using LotrTactics.Core.Scenarios;

namespace LotrTactics.Core.Runs;

/// <summary>How an army was broken in a battle (design §9).</summary>
public enum Broken
{
    /// <summary>Its morale broke, and it fell back along a route. It is still in the run.</summary>
    Retreated,

    /// <summary>Its morale broke with nowhere to go, or fell below the rout threshold, and it left the run.</summary>
    Routed,

    /// <summary>It was brought to zero strength, and left the run.</summary>
    Destroyed,
}

/// <summary>
/// <paramref name="Army"/>, of <paramref name="Faction"/>, was broken in the battle at <paramref name="Place"/> on
/// <paramref name="Tick"/>, as <paramref name="How"/> says. Plain data, so a run's broken armies can be written out
/// (ADR-0004).
/// </summary>
public sealed record BrokenArmy(string Army, string Faction, string Place, Broken How, int Tick);

/// <summary>A run's armies broken in battle, and the end conditions on armies and owners (spec "End conditions").</summary>
public sealed partial class Run
{
    private readonly List<BrokenArmy> _brokenArmies = [];

    /// <summary>The ids of the factions that have had an army in the run: from its start, or added by an anchor since.</summary>
    private readonly HashSet<string> _fielded = new(StringComparer.Ordinal);

    /// <summary>
    /// Every time an army retreated, routed or was destroyed in a battle so far, in the order it happened. An army removed
    /// by an anchor was not broken, and is not here.
    /// </summary>
    public IReadOnlyList<BrokenArmy> BrokenArmies => _brokenArmies;

    /// <summary>Records an army broken in <paramref name="happened"/>, if it tells of one.</summary>
    private void NoteBroken(BattleEvent happened)
    {
        var broken = happened switch
        {
            ArmyRetreated retreated => new BrokenArmy(retreated.Army.Id, retreated.Army.Faction, happened.Battle.Place, Broken.Retreated, Tick),
            ArmyRouted routed => new BrokenArmy(routed.Army.Id, routed.Army.Faction, happened.Battle.Place, Broken.Routed, Tick),
            ArmyDestroyed destroyed => new BrokenArmy(destroyed.Army.Id, destroyed.Army.Faction, happened.Battle.Place, Broken.Destroyed, Tick),
            _ => null,
        };
        if (broken is not null)
        {
            _brokenArmies.Add(broken);
        }
    }

    /// <summary>Whether the faction <paramref name="condition"/> names has fielded armies, and none of them remain.</summary>
    private bool AreBroken(ArmiesBrokenEndCondition condition) =>
        _fielded.Contains(condition.Faction) && !_armies.Exists(a => string.Equals(a.Faction, condition.Faction, StringComparison.Ordinal));

    /// <summary>Whether the place <paramref name="condition"/> names is owned by its faction, or by a faction on its side.</summary>
    private bool IsOwnedBy(OwnedByEndCondition condition) =>
        _owners.Of(condition.Place) is { } owner
        && (condition.Faction is { } faction
            ? string.Equals(owner, faction, StringComparison.Ordinal)
            : Dispositions.SideOf(Scenario.Factions.First(f => string.Equals(f.Id, owner, StringComparison.Ordinal)).Disposition) == condition.Side);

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
