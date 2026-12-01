namespace LotrTactics.Core.Scenarios;

/// <summary>
/// The tuning values for swaying (design §8, §16), scenario data like the battle values, so batch runs can settle them
/// without code changes.
/// </summary>
public sealed record SwayRules
{
    /// <summary>The values of a scenario that sets none.</summary>
    public static SwayRules Default { get; } = new();

    /// <summary>
    /// How far an envoy's won persuasion contest moves the faction's disposition towards the envoy's side (design §8). A
    /// whole number, 0 or more.
    /// </summary>
    public int EnvoyShift { get; init; } = 5;
}
