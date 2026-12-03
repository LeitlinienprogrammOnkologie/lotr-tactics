using System.Globalization;
using LotrTactics.Core.Armies;
using LotrTactics.Core.Beliefs;
using LotrTactics.Core.Characters;
using LotrTactics.Core.Chronicles;
using LotrTactics.Core.Decisions;
using LotrTactics.Core.Maps;

namespace LotrTactics.Core.Runs;

/// <summary>A run's armies (design §5, §9): how they march and are sighted, and the chronicle entries for it.</summary>
public sealed partial class Run
{
    private readonly BelievedThreats _threats = new();

    /// <summary>
    /// Marches every army through the tick in the order they stand, each deciding on what its faction believed at the
    /// start of the day (<paramref name="decisions"/>) and on who owns each place, which is open to see.
    /// </summary>
    /// <returns>What the armies did, in order.</returns>
    private List<ArmyMovement> MarchArmies(DecisionContext decisions)
    {
        var movements = new List<ArmyMovement>();
        var context = decisions with { OwnerOf = _owners.Of };
        _threats.MakeSureOf(changes: _captures.Count + SideChanges.Count + HostilityChanges.Count);
        for (int i = 0; i < _armies.Count; i++)
        {
            _armies[i] = March.OneTick(_armies[i], context, _threats, movements, DelayOf(_armies[i].Id));
        }

        return movements;
    }

    /// <summary>
    /// Whether <paramref name="company"/> marches with an army, its leader travelling in it (<see cref="ArmyLeaders"/>),
    /// and so makes no way of its own.
    /// </summary>
    private bool MarchesWithAnArmy(Company company) => ArmyLeaders.MarchedWith(company, _armies, _states) is not null;

    /// <summary>
    /// Takes the leader from every army whose leader no longer leads it, which costs it morale
    /// (<see cref="ArmyLeaders.SettleLeaderless"/>), and writes each, known to the army's faction and the leader's.
    /// </summary>
    private void SettleLeaderless()
    {
        foreach (var lost in ArmyLeaders.SettleLeaderless(_armies, _companies, _states, Scenario))
        {
            Write(
                Scenario.Templates.ArmyLeaderless!,
                Scenario.InFactionOrder([lost.Army.Faction, .. _states.FactionOf(lost.Leader) is { } faction ? [faction] : Array.Empty<string>()]),
                (ChronicleSlots.Army, lost.Army.Name),
                (ChronicleSlots.Character, Scenario.Character(lost.Leader).Name));
        }
    }

    /// <summary>Writes an army's departure or arrival, known to the army's own faction.</summary>
    private void Write(ArmyMovement movement)
    {
        var knownTo = _knowers.Only(movement.Army.Faction);
        var map = Scenario.Map;
        switch (movement)
        {
            case ArmyDeparture departure:
                Write(
                    Scenario.Templates.ArmyDeparture!,
                    knownTo,
                    (ChronicleSlots.Army, departure.Army.Name),
                    (ChronicleSlots.From, map.Place(departure.From).Name),
                    (ChronicleSlots.To, map.Place(departure.To).Name));
                break;
            case ArmyArrival arrival:
                Write(
                    Scenario.Templates.ArmyArrival!,
                    knownTo,
                    (ChronicleSlots.Army, arrival.Army.Name),
                    (ChronicleSlots.Place, map.Place(arrival.Place).Name));
                break;
            default:
                throw new NotSupportedException($"A {movement.GetType().Name} has no chronicle entry yet.");
        }
    }

    /// <summary>Writes each detection among <paramref name="news"/>, as <see cref="WriteEachOnce(List{Sighting})"/> does.</summary>
    private void WriteEachOnce(List<ArmySighting> news)
    {
        for (int next, i = 0; i < news.Count; i = next)
        {
            var first = news[i];
            for (next = i + 1; next < news.Count && first.IsOfTheSameDetectionAs(news[next]); next++)
            {
            }

            Write(first, next == i + 1 ? _knowers.Only(first.Faction) : _knowers.Of([], news[i..next].ConvertAll(s => s.Faction)));
        }
    }

    /// <summary>
    /// Writes a sighting of an army where it stood, with the strength it was seen with, known to
    /// <paramref name="knownTo"/>: the factions that made it.
    /// </summary>
    private void Write(ArmySighting sighting, IReadOnlyList<string> knownTo)
    {
        var map = Scenario.Map;
        string army = _armies.WithId(sighting.Army).Name;
        string strength = sighting.Strength.ToString(CultureInfo.InvariantCulture);
        switch (sighting.Position)
        {
            case AtPlace at:
                Write(
                    Scenario.Templates.ArmySightingAtPlace!,
                    knownTo,
                    (ChronicleSlots.Searcher, NameOfSearcher(sighting.Searcher)),
                    (ChronicleSlots.Army, army),
                    (ChronicleSlots.Strength, strength),
                    (ChronicleSlots.Place, map.Place(at.Place).Name));
                break;
            case OnRoute on:
                Write(
                    Scenario.Templates.ArmySightingOnRoute!,
                    knownTo,
                    (ChronicleSlots.Searcher, NameOfSearcher(sighting.Searcher)),
                    (ChronicleSlots.Army, army),
                    (ChronicleSlots.Strength, strength),
                    (ChronicleSlots.From, map.Place(on.From).Name),
                    (ChronicleSlots.To, map.Place(on.To).Name));
                break;
            default:
                throw new NotSupportedException($"A sighting of an army at a {sighting.Position.GetType().Name} has no chronicle entry yet.");
        }
    }

    /// <summary>The name of the company or army with the id <paramref name="searcher"/>, which made a sighting.</summary>
    private string NameOfSearcher(string searcher) =>
        _companies.WithId(searcher)?.Name
        ?? _armies.WithId(searcher).Name;
}
