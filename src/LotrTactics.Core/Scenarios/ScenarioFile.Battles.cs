using LotrTactics.Core.Armies;
using LotrTactics.Core.Chronicles;

namespace LotrTactics.Core.Scenarios;

/// <summary>
/// The numbers battles are fought by (design §9, §16), optional, each defaulting to <see cref="BattleRules.Default"/>'s:
/// <code>
/// "battles": {
///   "casualtyRate": 0.1,   // share of the enemy's strength, scaled by morale, a side loses each round; more than 0
///   "noise": 0.2,          // how much each army's losses vary from round to round; 0 or more
///   "moraleLoss": 100      // morale an army loses for losing its whole strength, in proportion for less; 0 or more
/// }
/// </code>
/// A scenario with armies needs the battle templates:
/// <code>
/// "templates": {
///   "battleBegins": "{date}: ... {place}.",            // armies of the two sides joining battle at a place
///   "battleEnds": "{date}: ... {place} ... {days} ... {goodLosses} ... {evilLosses}.",  // its length in days, each side's losses
///   "armyDestroyed": "{date}: {army} ... {place}."     // an army brought to zero strength in a battle
/// }
/// </code>
/// </summary>
public static partial class ScenarioFile
{
    private static BattleRules BattleRules(BattlesData? data)
    {
        var rules = Core.Armies.BattleRules.Default;
        if (data is null)
        {
            return rules;
        }

        return rules with
        {
            CasualtyRate = data.CasualtyRate switch
            {
                null => rules.CasualtyRate,
                > 0 => data.CasualtyRate.Value,
                _ => throw new FormatException($"battles.casualtyRate must be more than 0, but is {data.CasualtyRate}."),
            },
            Noise = NotNegative(data.Noise, rules.Noise, "battles.noise"),
            MoraleLoss = NotNegative(data.MoraleLoss, rules.MoraleLoss, "battles.moraleLoss"),
        };

        static double NotNegative(double? value, double otherwise, string where) =>
            value switch
            {
                null => otherwise,
                >= 0 => value.Value,
                _ => throw new FormatException($"{where} must be 0 or more, but is {value}."),
            };
    }

    private static ScenarioTemplates WithBattleTemplates(ScenarioTemplates templates, TemplatesData data, bool hasArmies) =>
        templates with
        {
            BattleBegins = ArmyTemplate("battleBegins", data.BattleBegins, hasArmies, ChronicleSlots.Date, ChronicleSlots.Place),
            BattleEnds = ArmyTemplate(
                "battleEnds", data.BattleEnds, hasArmies,
                ChronicleSlots.Date, ChronicleSlots.Place, ChronicleSlots.Days, ChronicleSlots.GoodLosses, ChronicleSlots.EvilLosses),
            ArmyDestroyed = ArmyTemplate(
                "armyDestroyed", data.ArmyDestroyed, hasArmies, ChronicleSlots.Date, ChronicleSlots.Army, ChronicleSlots.Place),
        };

    private sealed record BattlesData(double? CasualtyRate = null, double? Noise = null, double? MoraleLoss = null);
}
