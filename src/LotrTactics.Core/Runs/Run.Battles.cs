using System.Globalization;
using LotrTactics.Core.Chronicles;
using LotrTactics.Core.Factions;

namespace LotrTactics.Core.Runs;

/// <summary>A run's battles (design §9): the day's rounds, and the chronicle entries for them.</summary>
public sealed partial class Run
{
    private readonly Battles _battles = new();

    /// <summary>
    /// Fights the day's rounds wherever armies of opposite sides stand at a place (<see cref="Runs.Battles"/>), and writes
    /// what came of them. Each entry is known to the factions that have had an army at the place during the battle.
    /// </summary>
    private void FightBattles()
    {
        foreach (var happened in _battles.OneTick(_armies, Scenario, _random, Tick, BestLeadership))
        {
            Write(happened);
        }
    }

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
                Write(templates.BattleBegins!, knownTo, (ChronicleSlots.Place, place));
                break;
            case ArmyDestroyed destroyed:
                Write(templates.ArmyDestroyed!, knownTo, (ChronicleSlots.Army, destroyed.Army.Name), (ChronicleSlots.Place, place));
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
