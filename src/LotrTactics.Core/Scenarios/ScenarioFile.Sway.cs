namespace LotrTactics.Core.Scenarios;

/// <summary>
/// The scenario's tuning values for swaying factions (design §5, §8, §16). Its shape:
/// <code>
/// "sway": {
///   "leaderPull": 5,  // optional, a whole number, 0 or more, 5 if left out: the disposition points a faction's leader
///                     // pulls it each day toward the side they are in play for
///   "envoyShift": 5   // optional, a whole number, 0 or more, 5 if left out: how far an envoy's won contest moves the faction
/// }
/// </code>
/// A scenario without "sway", or a value left out, plays on <see cref="SwayRules.Default"/>'s.
/// </summary>
public static partial class ScenarioFile
{
    private static SwayRules Sway(SwayData? data)
    {
        var rules = SwayRules.Default;
        return data is null
            ? rules
            : rules with
            {
                LeaderPull = data.LeaderPull switch
                {
                    null => rules.LeaderPull,
                    >= 0 => data.LeaderPull.Value,
                    _ => throw new FormatException($"sway.leaderPull must be 0 or more, but is {data.LeaderPull}."),
                },
                EnvoyShift = data.EnvoyShift switch
                {
                    null => rules.EnvoyShift,
                    >= 0 => data.EnvoyShift.Value,
                    _ => throw new FormatException($"sway.envoyShift must be 0 or more, but is {data.EnvoyShift}."),
                },
            };
    }

    private sealed record SwayData(int? LeaderPull = null, int? EnvoyShift = null);
}
