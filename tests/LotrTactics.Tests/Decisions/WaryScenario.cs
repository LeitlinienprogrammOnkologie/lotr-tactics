using System.Globalization;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Scenarios;

namespace LotrTactics.Tests.Decisions;

/// <summary>
/// A scenario on <see cref="Map"/> in which a hunted company has a choice of ways. The walker, of the travellers, goes
/// from Home to Town as the company "walkers", with a caution of the test's choosing. The rider, of the hunters, rides
/// alone as the company "riders". If the test asks for one, the sharp-eyed scout, also of the travellers, walks alone
/// as the company "scout" and is how the travellers come to believe anything about the rider. A goal place of null
/// means no goal, so that company stays where it is.
/// </summary>
internal static class WaryScenario
{
    public const string Travellers = "travellers";

    public const string Hunters = "hunters";

    /// <summary>
    /// The walkers spend their first two days on the lane from Home to the Fork, and decide there on the third day
    /// (tick 2). From the Fork, the road by way of Midway takes 3 days to Town and has a danger of 2 on each of its
    /// two routes. The way through Greenwood takes 4.5 days and has a danger of 1 on each route. The Outpost lies
    /// off both ways, a day beyond Town.
    /// </summary>
    public const string Map =
        """
        {
          "name": "Wary map",
          "places": [
            { "id": "home", "name": "Home" },
            { "id": "fork", "name": "the Fork" },
            { "id": "midway", "name": "Midway" },
            { "id": "greenwood", "name": "Greenwood" },
            { "id": "town", "name": "Town" },
            { "id": "outpost", "name": "the Outpost" }
          ],
          "routes": [
            { "id": "home-fork", "between": ["home", "fork"], "travelDays": 2, "terrain": "lane", "danger": 0 },
            { "id": "fork-midway", "between": ["fork", "midway"], "travelDays": 1, "terrain": "road", "danger": 2 },
            { "id": "midway-town", "between": ["midway", "town"], "travelDays": 2, "terrain": "road", "danger": 2 },
            { "id": "fork-greenwood", "between": ["fork", "greenwood"], "travelDays": 2, "terrain": "forest", "danger": 1 },
            { "id": "greenwood-town", "between": ["greenwood", "town"], "travelDays": 2.5, "terrain": "forest", "danger": 1 },
            { "id": "town-outpost", "between": ["town", "outpost"], "travelDays": 1, "terrain": "lane", "danger": 0 }
          ]
        }
        """;

    /// <param name="hunters">
    /// The walker's caution about hunters, as JSON, or null for none. <see cref="Hunters"/> builds one.
    /// </param>
    /// <param name="dangerWeight">The walker's caution about the danger of routes, or null to leave it out.</param>
    /// <param name="routePreferences">The walker's route preferences, as the JSON inside the list.</param>
    public static string Json(
        string ridersAt = "outpost",
        string? ridersGo = null,
        string? scoutAt = null,
        string? scoutGoes = null,
        string? hunters = null,
        double? dangerWeight = null,
        string routePreferences = "") =>
        $$"""
        {
          "name": "Wary test",
          "calendar": "{{TestScenario.ShireCalendar}}",
          "map": "map.json",
          "start": "23 September 3018",
          {{TestScenario.Sides}}
          "templates": {
            "start": "{date}: the run starts.",
            "departure": "{date}: {company} set out from {from} for {to}.",
            "arrival": "{date}: {company} arrive at {place}.",
            "sightingAtPlace": "{date}: {searcher} spot {company} at {place}.",
            "sightingOnRoute": "{date}: {searcher} spot {company} between {from} and {to}."
          },
          "factions": [
            { "id": "travellers", "name": "The travellers", "members": ["walker"{{(scoutAt is null ? "" : ", \"scout\"")}}] },
            { "id": "hunters", "name": "The hunters", "members": ["rider"] }
          ],
          "characters": [
            { "id": "walker", "name": "The walker", "goals": [{{Goal("town")}}],
              "caution": { {{Join(
                  hunters is null ? null : $"\"hunters\": {hunters}",
                  dangerWeight is null ? null : $"\"dangerWeight\": {Number(dangerWeight.Value)}")}} },
              "routePreferences": [ {{routePreferences}} ] },
            { "id": "rider", "name": "The rider", "goals": [{{Goal(ridersGo)}}], "ratings": { "stealth": 1 } }
            {{(scoutAt is null ? "" : $$""", { "id": "scout", "name": "The scout", "goals": [{{Goal(scoutGoes)}}], "ratings": { "perception": 10 } }""")}}
          ],
          "companies": [
            { "id": "walkers", "name": "The walkers", "members": ["walker"], "at": "home" },
            { "id": "riders", "name": "The riders", "members": ["rider"], "at": "{{ridersAt}}" }
            {{(scoutAt is null ? "" : $$""", { "id": "scout", "name": "The scout", "members": ["scout"], "at": "{{scoutAt}}" }""")}}
          ],
          "endConditions": [
            { "kind": "date", "id": "deadline", "date": "30 October 3018", "template": "{date}: the deadline passes." }
          ]
        }
        """;

    /// <summary>A caution about hunters of <paramref name="factions"/>, each weighing <paramref name="weight"/> days.</summary>
    public static string HuntersOf(string factions = $"\"{Hunters}\"", double weight = 3, int staleAfter = 2) =>
        $$"""{ "factions": [{{factions}}], "weight": {{Number(weight)}}, "staleAfter": {{staleAfter}} }""";

    /// <summary>A route preference for <paramref name="route"/>.</summary>
    public static string Prefers(string route, double factor) =>
        $$"""{ "route": "{{route}}", "factor": {{Number(factor)}} }""";

    public static Scenario Load(string json) => TestScenario.Load(json, Map);

    private static string Goal(string? place) =>
        place is null ? "" : $$"""{ "kind": "reachPlace", "place": "{{place}}", "weight": 1 }""";

    private static string Join(params string?[] properties) => string.Join(", ", properties.OfType<string>());

    private static string Number(double value) => value.ToString(CultureInfo.InvariantCulture);
}
