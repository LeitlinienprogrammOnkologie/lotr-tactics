using System.Globalization;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Scenarios;

namespace LotrTactics.Tests.Decisions;

/// <summary>
/// A hunting scenario on <see cref="Map"/>. The walker, of the travellers, is the quarry and travels alone as the
/// company "walkers". The rider, of the hunters, hunts the walker and rides alone as the company "riders". If the test
/// asks for one, the watcher, also of the hunters, keeps watch as the company "watch". A goal place of null means no
/// goal, so that company stays where it is.
/// </summary>
internal static class HuntScenario
{
    public const string Travellers = "travellers";

    public const string Hunters = "hunters";

    /// <summary>
    /// A tree of places around the Crossroads: two branches of two one-day routes each to the north and the south, one
    /// to the east whose second route takes two days, and a thirty-day road to Farhaven. Being a tree, it has one way
    /// between any two places, and that way never strays further from the Crossroads than the further of its two ends.
    /// </summary>
    public const string Map =
        """
        {
          "name": "Hunt map",
          "places": [
            { "id": "crossroads", "name": "the Crossroads" },
            { "id": "northfield", "name": "Northfield" },
            { "id": "northmoor", "name": "Northmoor" },
            { "id": "southfield", "name": "Southfield" },
            { "id": "southmoor", "name": "Southmoor" },
            { "id": "eastfield", "name": "Eastfield" },
            { "id": "eastmoor", "name": "Eastmoor" },
            { "id": "farhaven", "name": "Farhaven" }
          ],
          "routes": [
            { "id": "crossroads-northfield", "between": ["crossroads", "northfield"], "travelDays": 1, "terrain": "road", "danger": 0 },
            { "id": "northfield-northmoor", "between": ["northfield", "northmoor"], "travelDays": 1, "terrain": "moor", "danger": 0 },
            { "id": "crossroads-southfield", "between": ["crossroads", "southfield"], "travelDays": 1, "terrain": "road", "danger": 0 },
            { "id": "southfield-southmoor", "between": ["southfield", "southmoor"], "travelDays": 1, "terrain": "moor", "danger": 0 },
            { "id": "crossroads-eastfield", "between": ["crossroads", "eastfield"], "travelDays": 1, "terrain": "road", "danger": 0 },
            { "id": "eastfield-eastmoor", "between": ["eastfield", "eastmoor"], "travelDays": 2, "terrain": "moor", "danger": 0 },
            { "id": "crossroads-farhaven", "between": ["crossroads", "farhaven"], "travelDays": 30, "terrain": "road", "danger": 0 }
          ]
        }
        """;

    /// <summary>The travel days from the Crossroads to each place on <see cref="Map"/>, worked out by hand.</summary>
    public static IReadOnlyDictionary<string, int> DaysFromCrossroads { get; } = new Dictionary<string, int>(StringComparer.Ordinal)
    {
        ["crossroads"] = 0,
        ["northfield"] = 1,
        ["northmoor"] = 2,
        ["southfield"] = 1,
        ["southmoor"] = 2,
        ["eastfield"] = 1,
        ["eastmoor"] = 3,
        ["farhaven"] = 30,
    };

    public static string Json(
        string walkerAt,
        string? walkerGoes = null,
        int walkerStealth = 5,
        int walkerPerception = 5,
        string ridersAt = "southmoor",
        int riderStealth = 5,
        string? watchAt = null,
        string? watchGoes = null,
        int staleAfter = 2,
        double searchWidening = 1) =>
        $$"""
        {
          "name": "Hunt test",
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
            { "id": "travellers", "name": "The travellers", "members": ["walker"] },
            { "id": "hunters", "name": "The hunters", "members": ["rider"{{(watchAt is null ? "" : ", \"watcher\"")}}] }
          ],
          "characters": [
            { "id": "walker", "name": "The walker", "goals": [{{Goal(walkerGoes)}}],
              "ratings": { "stealth": {{walkerStealth}}, "perception": {{walkerPerception}} } },
            { "id": "rider", "name": "The rider", "ratings": { "stealth": {{riderStealth}} }, "goals": [
              { "kind": "hunt", "character": "walker", "staleAfter": {{staleAfter}}, "searchWidening": {{Number(searchWidening)}}, "weight": 1 }
            ] }
            {{(watchAt is null ? "" : $$""", { "id": "watcher", "name": "The watcher", "goals": [{{Goal(watchGoes)}}], "ratings": { "perception": 10 } }""")}}
          ],
          "companies": [
            { "id": "walkers", "name": "The walkers", "members": ["walker"], "at": "{{walkerAt}}" },
            { "id": "riders", "name": "The riders", "members": ["rider"], "at": "{{ridersAt}}" }
            {{(watchAt is null ? "" : $$""", { "id": "watch", "name": "The watch", "members": ["watcher"], "at": "{{watchAt}}" }""")}}
          ],
          "endConditions": [
            { "kind": "date", "id": "deadline", "date": "30 October 3018", "template": "{date}: the deadline passes." }
          ]
        }
        """;

    public static Scenario Load(string json) => TestScenario.Load(json, Map);

    private static string Goal(string? place) =>
        place is null ? "" : $$"""{ "kind": "reachPlace", "place": "{{place}}", "weight": 1 }""";

    private static string Number(double value) => value.ToString(CultureInfo.InvariantCulture);
}
