using System.Globalization;
using LotrTactics.Core.Beliefs;
using LotrTactics.Core.Characters;
using LotrTactics.Core.Chronicles;
using LotrTactics.Core.Factions;

namespace LotrTactics.Core.Runs;

/// <summary>A run's battles (design §9): the day's rounds, and the chronicle entries for them.</summary>
public sealed partial class Run
{
    private readonly Battles _battles = new();

    /// <summary>
    /// Fights the day's rounds wherever armies of opposite sides stand at a place (<see cref="Runs.Battles"/>), breaking
    /// armies whose morale falls too low, puts the characters at those battles, and those overrun, at risk
    /// (<see cref="BattleRisk"/>), and writes what came of them. Each entry is known to the factions that have had an army
    /// or an active character at the place during the battle; a character falling in an overrun, to the factions with an
    /// army or an active character at the place. The factions a battle is known to learn that an army routed or destroyed
    /// there is gone (<see cref="FactionBeliefs.LearnGone"/>). A battle that begins at a fortified place is a siege, and its first
    /// entry says so. At each place, the characters who fell come after the battle beginning, and the items taken from
    /// them each after the character, known as they are. The risks are settled against the day as it stood before the
    /// rounds, and applied after them.
    /// </summary>
    /// <returns>The characters who made a risk contest today, whatever came of it.</returns>
    private HashSet<string> FightBattles()
    {
        var perils = BattleRisk.OneTick(Now);
        var knowers = perils.Select(p => p.Place).Distinct(StringComparer.Ordinal)
            .ToDictionary(place => place, place => Scenario.InFactionOrder([.. ArmyFactionsAt(place), .. CharacterFactionsAt(place)]), StringComparer.Ordinal);
        var events = _battles.OneTick(_armies, _owners, Scenario, _random, Tick, BestLeadership, CharacterFactionsAt);
        foreach (var place in Scenario.Map.Places)
        {
            bool AtPlace(BattleEvent e) => string.Equals(e.Battle.Place, place.Id, StringComparison.Ordinal);
            foreach (var began in events.Where(e => AtPlace(e) && e is BattleBegan))
            {
                Write(began);
            }

            foreach (var peril in perils.Where(p => string.Equals(p.Place, place.Id, StringComparison.Ordinal)))
            {
                Apply(peril, knowers[place.Id]);
            }

            foreach (var happened in events.Where(e => AtPlace(e) && e is not BattleBegan))
            {
                NoteBroken(happened);
                if (happened switch { ArmyRouted routed => routed.Army.Id, ArmyDestroyed destroyed => destroyed.Army.Id, _ => null } is { } gone)
                {
                    foreach (string faction in Scenario.InFactionOrder(happened.Battle.Factions))
                    {
                        _beliefs.Teach(faction, beliefs => beliefs.LearnGone(gone));
                    }
                }

                Write(happened);
            }
        }

        return [.. perils.Select(p => p.Character)];
    }

    /// <summary>
    /// Brings about what <paramref name="peril"/> settled, and writes it, with the items taken from the character,
    /// known to <paramref name="knownTo"/>. One taken goes to their captor; if the captor's company is gone by now, the
    /// enemy's army holds them where it stands.
    /// </summary>
    private void Apply(Peril peril, List<string> knownTo)
    {
        if (peril.Outcome == CharacterState.Active)
        {
            return;
        }

        string by = _companies.WithId(peril.Captor) is not null ? peril.Captor : peril.Enemy.Id;
        if (_states.Change(peril.Character, peril.Outcome, Tick, _companies, by) is not { } change)
        {
            return;
        }

        Write(
            change.To == CharacterState.Killed ? Scenario.Templates.KilledInBattle! : Scenario.Templates.TakenInBattle!,
            knownTo,
            (ChronicleSlots.Character, Scenario.Character(change.Character).Name),
            (ChronicleSlots.Army, peril.Enemy.Name),
            (ChronicleSlots.Place, Scenario.Map.Place(peril.Place).Name));
        foreach (var transfer in _items.TakeFrom(change, peril.Companions, _companies, _states, Tick))
        {
            Write(transfer, knownTo);
        }
    }

    /// <summary>The factions of the armies at <paramref name="place"/>.</summary>
    private IEnumerable<string> ArmyFactionsAt(string place) =>
        _armies.Where(a => a.Position is Maps.AtPlace at && string.Equals(at.Place, place, StringComparison.Ordinal)).Select(a => a.Faction);

    /// <summary>The factions of the characters who act at <paramref name="place"/>.</summary>
    private IEnumerable<string> CharacterFactionsAt(string place) =>
        Scenario.Characters
            .Where(c => Whereabouts.IsAt(c.Id, place, _companies, _states.Acts))
            .Select(c => _states.FactionOf(c.Id))
            .OfType<string>();

    /// <summary>
    /// The best leadership among the characters who act for <paramref name="side"/> at <paramref name="place"/>, army
    /// leaders among them, since their companies stand where their armies do; 0 if there are none.
    /// </summary>
    private int BestLeadership(string place, Side side) =>
        Scenario.Characters
            .Where(c => _states.Acts(c.Id) && _states.SideOf(c.Id) == side && Whereabouts.IsAt(c.Id, place, _companies, _states.Acts))
            .Select(c => c.Ratings.Leadership)
            .DefaultIfEmpty(0)
            .Max();

    private void Write(BattleEvent happened)
    {
        var templates = Scenario.Templates;
        var knownTo = Scenario.InFactionOrder(happened.Battle.Factions);
        string place = Scenario.Map.Place(happened.Battle.Place).Name;
        switch (happened)
        {
            case BattleBegan:
                var begins = Scenario.FortificationsOf(happened.Battle.Place) > 0 ? templates.SiegeBegins! : templates.BattleBegins!;
                Write(begins, knownTo, (ChronicleSlots.Place, place));
                break;
            case ArmyDestroyed destroyed:
                Write(templates.ArmyDestroyed!, knownTo, (ChronicleSlots.Army, destroyed.Army.Name), (ChronicleSlots.Place, place));
                break;
            case ArmyRetreated retreated:
                Write(
                    templates.ArmyRetreats!,
                    knownTo,
                    (ChronicleSlots.Army, retreated.Army.Name),
                    (ChronicleSlots.From, place),
                    (ChronicleSlots.To, Scenario.Map.Place(retreated.To).Name));
                break;
            case ArmyRouted routed:
                Write(templates.ArmyRouts!, knownTo, (ChronicleSlots.Army, routed.Army.Name), (ChronicleSlots.Place, place));
                break;
            case BattleEnded ended:
                Write(
                    templates.BattleEnds!,
                    knownTo,
                    (ChronicleSlots.Place, place),
                    (ChronicleSlots.Days, ended.Battle.Rounds.ToString(CultureInfo.InvariantCulture)),
                    (ChronicleSlots.GoodLosses, ended.Battle.LossesOf(Side.Good).ToString(CultureInfo.InvariantCulture)),
                    (ChronicleSlots.EvilLosses, ended.Battle.LossesOf(Side.Evil).ToString(CultureInfo.InvariantCulture)));
                break;
            default:
                throw new NotSupportedException($"A {happened.GetType().Name} has no chronicle entry yet.");
        }
    }
}
