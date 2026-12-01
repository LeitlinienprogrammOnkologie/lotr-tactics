namespace LotrTactics.Core.Scenarios;

/// <summary>
/// The tuning values for swaying factions (design §5, §8, §16), scenario data like the battle values, so batch runs can
/// settle them without code changes.
/// </summary>
public sealed record SwayRules
{
    /// <summary>The values of a scenario that sets none.</summary>
    public static SwayRules Default { get; } = new();

    /// <summary>
    /// The disposition points a faction's leader pulls its disposition each day toward the side they are in play for
    /// (design §5): their own while they are active, the side they switched to once they are corrupted. The pull stops
    /// at ±100. 0 or more; 0 means no leader pulls.
    /// </summary>
    public int LeaderPull { get; init; } = 5;

    /// <summary>
    /// How far an envoy's won persuasion contest moves the faction's disposition towards the envoy's side (design §8). A
    /// whole number, 0 or more.
    /// </summary>
    public int EnvoyShift { get; init; } = 5;
}
