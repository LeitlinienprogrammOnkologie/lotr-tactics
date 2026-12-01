namespace LotrTactics.Core.Armies;

/// <summary>
/// The numbers battles are fought by (design §9, §16), from the scenario's <c>battles</c> section. Each has a starting
/// value that batch runs will settle; a scenario that leaves one out fights with <see cref="Default"/>'s.
/// </summary>
public sealed record BattleRules
{
    /// <summary>The starting values (design §16).</summary>
    public static BattleRules Default { get; } = new();

    /// <summary>
    /// The share of the enemy's effective strength (strength scaled by morale) that a side loses in troops each round,
    /// before noise. More than 0.
    /// </summary>
    public double CasualtyRate { get; init; } = 0.1;

    /// <summary>
    /// How much a round's casualties vary: each army's losses are scaled by 1 plus this times a standard normal draw,
    /// and never fall below 0. 0 or more; 0 makes every round exact.
    /// </summary>
    public double Noise { get; init; } = 0.2;

    /// <summary>
    /// The morale an army loses for losing its whole strength in a round: losing a share of its strength costs that
    /// share of this. 0 or more.
    /// </summary>
    public double MoraleLoss { get; init; } = 100;
}
