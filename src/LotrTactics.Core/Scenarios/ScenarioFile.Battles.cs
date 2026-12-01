using LotrTactics.Core.Armies;
using LotrTactics.Core.Chronicles;

namespace LotrTactics.Core.Scenarios;

/// <summary>
/// The scenario's tuning values for armies and battles (design §9, §16). Its shape:
/// <code>
/// "battles": {
///   "armyDetectionBonus": 20,  // optional, 0 or more, 20 if left out: rating points added to detecting an army
///   "armyCaution": 0.1,        // optional, 0 or more: how much an army weighs believed stronger hostile armies against its goals
///   "leadershipBonus": 0.05,   // optional, 0 or more: a side's strength is scaled by 1 + this x its best leadership present
///   "leaderlessMoraleLoss": 20, // optional, 0 or more: morale an army loses when its leader is killed, subdued or gives up
///   "casualtyRate": 0.1,       // optional, more than 0: share of the enemy's strength, scaled by morale, a side loses each round
///   "noise": 0.2,              // optional, 0 or more: how much each army's losses vary from round to round
///   "moraleLoss": 100,         // optional, 0 or more: morale an army loses for losing its whole strength, in proportion for less
///   "fortificationsFactor": 0.5,  // optional, 0 or more: a garrison's losses are divided by 1 plus this times the fortifications
///   "breakThreshold": 30,      // optional, 0 to 100: morale below which an army breaks after a round and retreats
///   "routThreshold": 10        // optional, 0 to breakThreshold: morale below which a broken army routs even with somewhere to go
/// }
/// </code>
/// A scenario without "battles", or a value left out, plays on <see cref="BattleRules.Default"/>'s. A scenario with
/// armies needs the battle templates:
/// <code>
/// "templates": {
///   "battleBegins": "{date}: ... {place}.",            // armies of the two sides joining battle at a place
///   "battleEnds": "{date}: ... {place} ... {days} ... {goodLosses} ... {evilLosses}.",  // its length in days, each side's losses
///   "armyDestroyed": "{date}: {army} ... {place}.",    // an army brought to zero strength in a battle
///   "armyRetreats": "{date}: {army} ... {from} ... {to}.",  // a broken army leaving the battle along a route
///   "armyRouts": "{date}: {army} ... {place}.",        // a broken army with nowhere to go, or below the rout threshold, leaving the run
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

        rules = rules with
        {
            ArmyDetectionBonus = NotNegative(data.ArmyDetectionBonus, rules.ArmyDetectionBonus, "battles.armyDetectionBonus"),
            ArmyCaution = NotNegative(data.ArmyCaution, rules.ArmyCaution, "battles.armyCaution"),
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
            FortificationsFactor = NotNegative(data.FortificationsFactor, rules.FortificationsFactor, "battles.fortificationsFactor"),
            BreakThreshold = MoraleFrom(data.BreakThreshold, rules.BreakThreshold, "battles.breakThreshold"),
            RoutThreshold = MoraleFrom(data.RoutThreshold, rules.RoutThreshold, "battles.routThreshold"),
        };
        return rules.RoutThreshold <= rules.BreakThreshold
            ? rules
            : throw new FormatException(
                $"battles.routThreshold must not be more than battles.breakThreshold ({rules.BreakThreshold}), but is {rules.RoutThreshold}.");

        static double NotNegative(double? value, double otherwise, string where) =>
            value switch
            {
                null => otherwise,
                >= 0 => value.Value,
                _ => throw new FormatException($"{where} must be 0 or more, but is {value}."),
            };

        static double MoraleFrom(double? value, double otherwise, string where) =>
            value switch
            {
                null => otherwise,
                >= Army.LowestMorale and <= Army.HighestMorale => value.Value,
                _ => throw new FormatException($"{where} must be from {Army.LowestMorale} to {Army.HighestMorale}, but is {value}."),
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
            ArmyRetreats = ArmyTemplate(
                "armyRetreats", data.ArmyRetreats, hasArmies, ChronicleSlots.Date, ChronicleSlots.Army, ChronicleSlots.From, ChronicleSlots.To),
            ArmyRouts = ArmyTemplate("armyRouts", data.ArmyRouts, hasArmies, ChronicleSlots.Date, ChronicleSlots.Army, ChronicleSlots.Place),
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
        double? ArmyDetectionBonus = null,
        double? ArmyCaution = null,
        double? LeadershipBonus = null,
        double? LeaderlessMoraleLoss = null,
        double? CasualtyRate = null,
        double? Noise = null,
        double? MoraleLoss = null,
        double? FortificationsFactor = null,
        double? BreakThreshold = null,
        double? RoutThreshold = null);
}
