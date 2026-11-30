using LotrTactics.Core.Decisions;
using LotrTactics.Core.Maps;

namespace LotrTactics.Core.Scenarios;

/// <summary>
/// A character's caution and route preferences (design §4, §7), both optional. Their shape, on a character:
/// <code>
/// "caution": {
///   "dangerWeight": 0.5,               // optional, 0 or more: travel days per point of a route's danger
///   "hunters": {                       // optional
///     "factions": [ "faction-id" ],    // the factions that hunt the character
///     "weight": 3,                     // 0 or more: travel days per hunter believed near a route
///     "staleAfter": 2                  // 0 or more: how many days old a sighting can be and still be heeded
///   }
/// },
/// "routePreferences": [
///   { "route": "route-id", "factor": 0.5 }   // more than 0: the route's travel days count this many times over
/// ]
/// </code>
/// </summary>
public static partial class ScenarioFile
{
    /// <param name="factions">The ids of every faction in the scenario.</param>
    private static Caution ToCaution(CautionData? data, string where, IReadOnlyList<string> factions)
    {
        if (data is null)
        {
            return Caution.None;
        }

        var hunters = data.Hunters ?? new HuntersData([], 0, 0);
        foreach (string faction in hunters.Factions)
        {
            if (!factions.Contains(faction, StringComparer.Ordinal))
            {
                throw new FormatException($"{where}.hunters.factions names '{faction}', which is not one of the scenario's factions.");
            }
        }

        return new Caution(
            NotNegative(data.DangerWeight ?? 0, $"{where}.dangerWeight"),
            hunters.Factions,
            NotNegative(hunters.Weight, $"{where}.hunters.weight"),
            (int)NotNegative(hunters.StaleAfter, $"{where}.hunters.staleAfter"));

        static decimal NotNegative(decimal value, string what) =>
            value >= 0 ? value : throw new FormatException($"{what} must be 0 or more, but is {value}.");
    }

    private static List<RoutePreference> ToRoutePreferences(IReadOnlyList<RoutePreferenceData>? data, string where, Map map)
    {
        var preferences = new List<RoutePreference>();
        for (int i = 0; i < (data?.Count ?? 0); i++)
        {
            string at = $"{where}[{i}]";
            var preference = data![i];
            if (!map.Routes.Any(r => string.Equals(r.Id, preference.Route, StringComparison.Ordinal)))
            {
                throw new FormatException($"{at}.route names '{preference.Route}', which is not a route on the map '{map.Name}'.");
            }

            if (preferences.Exists(p => string.Equals(p.Route, preference.Route, StringComparison.Ordinal)))
            {
                throw new FormatException($"{at}.route names '{preference.Route}', which the character already has a preference for.");
            }

            if (!(preference.Factor > 0))
            {
                throw new FormatException($"{at}.factor must be more than 0, but is {preference.Factor}.");
            }

            preferences.Add(new RoutePreference(preference.Route, preference.Factor));
        }

        return preferences;
    }

    private sealed record CautionData(decimal? DangerWeight = null, HuntersData? Hunters = null);

    private sealed record HuntersData(IReadOnlyList<string> Factions, decimal Weight, int StaleAfter);

    private sealed record RoutePreferenceData(string Route, decimal Factor);
}
