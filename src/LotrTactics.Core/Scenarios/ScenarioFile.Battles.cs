using LotrTactics.Core.Chronicles;

namespace LotrTactics.Core.Scenarios;

/// <summary>
/// The scenario's tuning values for armies and battles (design §9, §16). Its shape:
/// <code>
/// "battles": {
///   "armyDetectionBonus": 20,  // optional, 0 or more, 20 if left out: rating points added to detecting an army
///   "leadershipBonus": 0.05,   // optional, 0 or more: a side's strength is scaled by 1 + this x its best leadership present
///   "leaderlessMoraleLoss": 20, // optional, 0 or more: morale an army loses when its leader is killed, subdued or gives up
///   "casualtyRate": 0.1,       // optional, more than 0: share of the enemy's strength, scaled by morale, a side loses each round
///   "noise": 0.2,              // optional, 0 or more: how much each army's losses vary from round to round
///   "moraleLoss": 100          // optional, 0 or more: morale an army loses for losing its whole strength, in proportion for less
/// }
/// </code>
/// A scenario without "battles", or a value left out, plays on <see cref="BattleRules.Default"/>'s. A scenario with
/// armies needs the battle templates:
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
    private static BattleRules Battles(BattlesData? data)
    {
        var rules = BattleRules.Default;
        if (data is null)
        {
            return rules;
        }

        return rules with
        {
            ArmyDetectionBonus = NotNegative(data.ArmyDetectionBonus, rules.ArmyDetectionBonus, "battles.armyDetectionBonus"),
            LeadershipBonus = NotNegative(data.LeadershipBonus, rules.LeadershipBonus, "battles.leadershipBonus"),
            LeaderlessMoraleLoss = NotNegative(data.LeaderlessMoraleLoss, rules.LeaderlessMoraleLoss, "battles.leaderlessMoraleLoss"),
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

    private sealed record BattlesData(
        double? ArmyDetectionBonus = null,
        double? LeadershipBonus = null,
        double? LeaderlessMoraleLoss = null,
        double? CasualtyRate = null, double? Noise = null, double? MoraleLoss = null);
}
