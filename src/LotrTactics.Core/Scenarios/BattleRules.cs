namespace LotrTactics.Core.Scenarios;

/// <summary>
/// The tuning values for armies and battles (design §9, §16), scenario data like the contest steepness, so batch runs
/// can settle them without code changes.
/// </summary>
public sealed record BattleRules
{
    /// <summary>The values of a scenario that sets none.</summary>
    public static BattleRules Default { get; } = new();

    /// <summary>
    /// The rating points added to a detection contest against an army (design §9): armies are much easier to see than
    /// companies, so with the default of 20 a host within reach is in practice always seen. 0 or more.
    /// </summary>
    public double ArmyDetectionBonus { get; init; } = 20;
}
