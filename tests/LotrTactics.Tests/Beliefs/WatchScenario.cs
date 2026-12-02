using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Scenarios;

namespace LotrTactics.Tests.Beliefs;

/// <summary>
/// A scenario on <see cref="TestScenario.TravelMap"/> with two companies in two factions. The walkers (the walker and
/// the friend, of the travellers) start at Ashford. The watch (the watcher and the lookout, of the watchers) starts at
/// a place of the test's choosing. A goal place of null means no goal, so that company stays where it is.
/// <c>ends</c> goes before the date end condition "deadline", so it must end in a comma. <c>anchors</c> fills the list of anchors.
/// <c>reach</c>, if given, is how far along the routes from a place a company there sees (design §9).
/// </summary>
internal static class WatchScenario
{
    public const string Travellers = "travellers";

    public const string Watchers = "watchers";

    public static string Json(
        string? walkersGo = null,
        string watchAt = "brookend",
        string? watchGoes = null,
        int walkerStealth = 5,
        int walkerPerception = 5,
        int friendStealth = 5,
        int watcherPerception = 5,
        int lookoutPerception = 5,
        bool oneFaction = false,
        string ends = "",
        string anchors = "",
        string? reach = null) =>
        $$"""
        {
          "name": "Watch test",
          "calendar": "{{TestScenario.ShireCalendar}}",
          "map": "map.json",
          "start": "23 September 3018",
          {{TestScenario.Sides}}
          "templates": {
            "start": "{date}: the run starts.",
            "effectSkipped": "{date}: part of {anchor} comes to nothing for {subject}.",
            "departure": "{date}: {company} set out from {from} for {to}.",
            "arrival": "{date}: {company} arrive at {place}.",
            "sightingAtPlace": "{date}: {searcher} spot {company} at {place}.",
            "sightingOnRoute": "{date}: {searcher} spot {company} between {from} and {to}."
          },
          "factions": [
            {{(oneFaction
                ? """{ "id": "travellers", "name": "The travellers", "members": ["walker", "friend", "watcher", "lookout"] }"""
                : """
                  { "id": "travellers", "name": "The travellers", "members": ["walker", "friend"] },
                  { "id": "watchers", "name": "The watchers", "members": ["watcher", "lookout"] }
                  """)}}
          ],
          "characters": [
            { "id": "walker", "name": "The walker", "goals": [{{Goal(walkersGo)}}], "ratings": { "stealth": {{walkerStealth}}, "perception": {{walkerPerception}} } },
            { "id": "friend", "name": "The friend", "ratings": { "stealth": {{friendStealth}} } },
            { "id": "watcher", "name": "The watcher", "goals": [{{Goal(watchGoes)}}], "ratings": { "perception": {{watcherPerception}} } },
            { "id": "lookout", "name": "The lookout", "ratings": { "perception": {{lookoutPerception}} } }
          ],
          "companies": [
            { "id": "walkers", "name": "The walkers", "members": ["walker", "friend"], "at": "ashford" },
            { "id": "watch", "name": "The watch", "members": ["watcher", "lookout"], "at": "{{watchAt}}" }
          ],
          "anchors": [ {{anchors}} ],
          {{(reach is null ? "" : $$"""
                                  "detection": { "reach": {{reach}} },
                                  """)}}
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
