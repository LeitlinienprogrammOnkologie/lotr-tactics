namespace LotrTactics.Core.Scenarios;

/// <summary>
/// The scenario's tuning values for swaying factions (design §5, §8, §16), each a whole number of disposition points. Its
/// shape:
/// <code>
/// "sway": {
///   "leaderPull": 5,  // optional, 0 or more, 5 if left out: the disposition points a faction's leader
///                     // pulls it each day toward the side they are in play for
///   "envoyShift": 5,  // optional, 0 or more, 5 if left out: how far an envoy's won contest moves the faction
///   "harmShift": 5    // optional, 0 or more, 5 if left out: how far harm by a side to a place a faction cares about
///                     // moves it away from that side, for each such place and day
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
                LeaderPull = NotNegative(data.LeaderPull, rules.LeaderPull, "sway.leaderPull"),
                EnvoyShift = NotNegative(data.EnvoyShift, rules.EnvoyShift, "sway.envoyShift"),
                HarmShift = NotNegative(data.HarmShift, rules.HarmShift, "sway.harmShift"),
            };

        static int NotNegative(int? value, int otherwise, string where) =>
            value switch
            {
                null => otherwise,
                >= 0 => value.Value,
                _ => throw new FormatException($"{where} must be 0 or more, but is {value}."),
            };
    }

    private sealed record SwayData(int? LeaderPull = null, int? EnvoyShift = null, int? HarmShift = null);
}
