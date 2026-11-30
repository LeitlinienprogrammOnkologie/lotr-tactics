using System.Globalization;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Scenarios;

namespace LotrTactics.Tests.Encounters;

/// <summary>
/// An encounter scenario on <see cref="TestScenario.TravelMap"/> with two factions on opposite sides. The walker, of the
/// travellers, travels as the company "walkers", with the friend if the test asks for one. The rider, of the hunters,
/// rides alone as the company "riders". If the test asks for one, the champion, also of the travellers, stands guard as
/// the company "guard". Everyone starts at Ashford unless the test says otherwise. A goal place of null means no goal,
/// so that company stays where it is. Ratings the test leaves out are 5.
/// </summary>
internal static class EncounterScenario
{
    public const string Travellers = "travellers";

    public const string Hunters = "hunters";

    public static string Json(
        Stats? walker = null,
        string? walkerGoes = null,
        Stats? friend = null,
        Stats? rider = null,
        string? riderGoes = null,
        Stats? champion = null,
        string guardAt = "ashford",
        string? guardGoes = null,
        string walkersAt = "ashford",
        string ridersAt = "ashford",
        int travellersDisposition = 100,
        int huntersDisposition = -100,
        string ends = "") =>
        $$"""
        {
          "name": "Encounter test",
          "calendar": "{{TestScenario.ShireCalendar}}",
          "map": "map.json",
          "start": "23 September 3018",
          "templates": {
            "start": "{date}: the run starts.",
            "departure": "{date}: {company} set out from {from} for {to}.",
            "arrival": "{date}: {company} arrive at {place}.",
            "encounterAtPlace": "{date}: {searcher} fall upon {company} at {place}.",
            "encounterOnRoute": "{date}: {searcher} fall upon {company} between {from} and {to}.",
            "subdued": "{date}: {character} is taken by {company}.",
            "killed": "{date}: {character} is killed by {company}.",
            "escape": "{date}: {character} gets away from {company}.",
            "sightingAtPlace": "{date}: {searcher} spot {company} at {place}.",
            "sightingOnRoute": "{date}: {searcher} spot {company} between {from} and {to}."
          },
          "factions": [
            { "id": "travellers", "name": "The travellers", "disposition": {{travellersDisposition}},
              "members": ["walker"{{(friend is null ? "" : ", \"friend\"")}}{{(champion is null ? "" : ", \"champion\"")}}] },
            { "id": "hunters", "name": "The hunters", "disposition": {{huntersDisposition}}, "members": ["rider"] }
          ],
          "characters": [
            { "id": "walker", "name": "The walker", "goals": [{{Goal(walkerGoes)}}], "ratings": {{(walker ?? new Stats()).Json}} },
            { "id": "rider", "name": "The rider", "goals": [{{Goal(riderGoes)}}], "ratings": {{(rider ?? new Stats()).Json}} }
            {{(friend is null ? "" : $$""", { "id": "friend", "name": "The friend", "ratings": {{friend.Json}} }""")}}
            {{(champion is null ? "" : $$""", { "id": "champion", "name": "The champion", "goals": [{{Goal(guardGoes)}}], "ratings": {{champion.Json}} }""")}}
          ],
          "companies": [
            { "id": "walkers", "name": "The walkers", "members": ["walker"{{(friend is null ? "" : ", \"friend\"")}}], "at": "{{walkersAt}}" },
            { "id": "riders", "name": "The riders", "members": ["rider"], "at": "{{ridersAt}}" }
            {{(champion is null ? "" : $$""", { "id": "guard", "name": "The guard", "members": ["champion"], "at": "{{guardAt}}" }""")}}
          ],
          "endConditions": [
            {{ends}}
            { "kind": "date", "id": "deadline", "date": "30 October 3018", "template": "{date}: the deadline passes." }
          ]
        }
        """;

    public static Scenario Load(string json) => TestScenario.Load(json, TestScenario.TravelMap);

    private static string Goal(string? place) =>
        place is null ? "" : $$"""{ "kind": "reachPlace", "place": "{{place}}", "weight": 1 }""";
}

/// <summary>A character's ratings for an <see cref="EncounterScenario"/>; persuasion plays no part in encounters.</summary>
internal sealed record Stats(int Prowess = 5, int Stealth = 5, int Perception = 5, int Leadership = 5)
{
    public string Json =>
        string.Create(
            CultureInfo.InvariantCulture,
            $$"""{ "prowess": {{Prowess}}, "stealth": {{Stealth}}, "perception": {{Perception}}, "leadership": {{Leadership}} }""");
}
