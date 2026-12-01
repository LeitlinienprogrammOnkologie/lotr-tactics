using System.Globalization;
using LotrTactics.Core.Chronicles;
using LotrTactics.Core.Factions;

namespace LotrTactics.Core.Runs;

/// <summary>A run's battles (design §9): the day's rounds, and the chronicle entries for them.</summary>
public sealed partial class Run
{
    private readonly Battles _battles = new();

    /// <summary>
    /// Fights the day's rounds wherever armies of opposite sides stand at a place (<see cref="Runs.Battles"/>), breaking
    /// armies whose morale falls too low, and writes what came of them. Each entry is known to the factions that have had
    /// an army at the place during the battle. A battle that begins at a fortified place is a siege, and its first entry
    /// says so.
    /// </summary>
    private void FightBattles()
    {
        foreach (var happened in _battles.OneTick(_armies, _owners, Scenario, _random, Tick))
        {
            NoteBroken(happened);
            Write(happened);
        }
    }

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
