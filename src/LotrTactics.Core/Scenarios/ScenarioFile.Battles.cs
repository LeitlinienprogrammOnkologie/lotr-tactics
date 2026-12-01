using LotrTactics.Core.Armies;
using LotrTactics.Core.Chronicles;

namespace LotrTactics.Core.Scenarios;

/// <summary>
/// The scenario's tuning values for armies and battles (design §9, §16). Its shape:
/// <code>
/// "battles": {
///   "armyDetectionBonus": 20,  // optional, 0 or more, 20 if left out: rating points added to detecting an army
///   "casualtyRate": 0.1,       // optional, more than 0: share of the enemy's strength, scaled by morale, a side loses each round
///   "noise": 0.2,              // optional, 0 or more: how much each army's losses vary from round to round
///   "moraleLoss": 100,         // optional, 0 or more: morale an army loses for losing its whole strength, in proportion for less
///   "fortificationsFactor": 0.5  // optional, 0 or more: a garrison's losses are divided by 1 plus this times the fortifications
/// }
/// </code>
/// A scenario without "battles", or a value left out, plays on <see cref="BattleRules.Default"/>'s. A scenario with
/// armies needs the battle templates:
/// <code>
/// "templates": {
///   "battleBegins": "{date}: ... {place}.",            // armies of the two sides joining battle at a place
///   "battleEnds": "{date}: ... {place} ... {days} ... {goodLosses} ... {evilLosses}.",  // its length in days, each side's losses
///   "armyDestroyed": "{date}: {army} ... {place}.",    // an army brought to zero strength in a battle
///   "siegeBegins": "{date}: ... {place}."              // a battle beginning at a fortified place, in place of battleBegins;
///                                                      // needed only when a place's fortifications are above 0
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
            CasualtyRate = data.CasualtyRate switch
            {
                null => rules.CasualtyRate,
                > 0 => data.CasualtyRate.Value,
                _ => throw new FormatException($"battles.casualtyRate must be more than 0, but is {data.CasualtyRate}."),
            },
            Noise = NotNegative(data.Noise, rules.Noise, "battles.noise"),
            MoraleLoss = NotNegative(data.MoraleLoss, rules.MoraleLoss, "battles.moraleLoss"),
            FortificationsFactor = NotNegative(data.FortificationsFactor, rules.FortificationsFactor, "battles.fortificationsFactor"),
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

    private static ScenarioTemplates WithSiegeTemplate(
        ScenarioTemplates templates, TemplatesData data, bool hasArmies, IReadOnlyList<ScenarioPlace> places) =>
        templates with
        {
            SiegeBegins = data.SiegeBegins is { } text
                ? At("templates.siegeBegins", () => ChronicleTemplate.Parse(text, ChronicleSlots.Date, ChronicleSlots.Place))
                : hasArmies && places.Any(p => p.Fortifications > 0)
                    ? throw new FormatException("templates.siegeBegins is needed, because the scenario has armies and a fortified place.")
                    : null,
        };

    private sealed record BattlesData(
        double? ArmyDetectionBonus = null, double? CasualtyRate = null, double? Noise = null, double? MoraleLoss = null,
        double? FortificationsFactor = null);
}
