namespace LotrTactics.Core.Scenarios;

/// <summary>
/// The scenario's tuning values for armies and battles (design §9, §16). Its shape:
/// <code>
/// "battles": {
///   "armyDetectionBonus": 20   // optional, 0 or more, 20 if left out: rating points added to detecting an army
/// }
/// </code>
/// A scenario without "battles" plays on <see cref="BattleRules.Default"/>.
/// </summary>
public static partial class ScenarioFile
{
    private static BattleRules Battles(BattlesData? data) =>
        data is null ? BattleRules.Default
        : new BattleRules
        {
            ArmyDetectionBonus = data.ArmyDetectionBonus switch
            {
                null => BattleRules.Default.ArmyDetectionBonus,
                >= 0 => data.ArmyDetectionBonus.Value,
                _ => throw new FormatException($"battles.armyDetectionBonus must be 0 or more, but is {data.ArmyDetectionBonus}."),
            },
        };

    private sealed record BattlesData(double? ArmyDetectionBonus = null);
}
