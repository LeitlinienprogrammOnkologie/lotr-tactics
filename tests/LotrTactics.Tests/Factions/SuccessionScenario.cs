using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Scenarios;

namespace LotrTactics.Tests.Factions;

/// <summary>
/// A scenario for faction leaders and their lines of succession (spec "Faction leaders"), on
/// <see cref="TestScenario.TravelMap"/>, with a good, an evil and a neutral faction:
/// <list type="bullet">
/// <item>The realm (+100): the king, the heir and the nephew, who wait at Ashford as the court. The king leads it, then
/// the heir, then the nephew, unless the test says otherwise.</item>
/// <item>The horde (−100): the villain, who waits at Coldwell as the raiders and leads it.</item>
/// <item>The woods (+40, neutral): the warden, who waits at Dunmere as the grove and leads it, with no one after him.</item>
/// </list>
/// Nobody has a goal and nobody sees beyond their own place, so nobody moves or meets anybody unless an anchor says so
/// (<see cref="Runs.EffectScenario.Anchor"/>), and the run ends on 30 September 3018. It has every template a change of
/// state brought by an anchor can need, the template for a succession, and those for a change of side, which a leader's
/// pull can bring (<see cref="Sway.SwayScenario.SideTemplates"/>).
/// </summary>
internal static class SuccessionScenario
{
    public const string Realm = "realm";

    public const string Horde = "horde";

    public const string Woods = "woods";

    /// <summary>The realm's leader and line of succession as the scenario writes them, which tests can replace.</summary>
    public const string RealmsLine = "\"leader\": \"king\", \"succession\": [\"heir\", \"nephew\"]";

    /// <summary>The template for a succession as the scenario writes it.</summary>
    public const string SuccessionTemplate = "\"succession\": \"{date}: {character} now leads {faction}.\"";

    public static string Json(string realmsLine = RealmsLine) =>
        $$"""
        {
          "name": "Succession test",
          "calendar": "{{TestScenario.ShireCalendar}}",
          "map": "map.json",
          "start": "23 September 3018",
          "templates": {
            "start": "{date}: the run starts.",
            "departure": "{date}: {company} set out from {from} for {to}.",
            "arrival": "{date}: {company} arrive at {place}.",
            "sightingAtPlace": "{date}: {searcher} spot {company} at {place}.",
            "sightingOnRoute": "{date}: {searcher} spot {company} between {from} and {to}.",
            "encounterAtPlace": "{date}: {searcher} fall upon {company} at {place}.",
            "encounterOnRoute": "{date}: {searcher} fall upon {company} between {from} and {to}.",
            "subdued": "{date}: {character} is taken by {company}.",
            "killed": "{date}: {character} is killed by {company}.",
            "escape": "{date}: {character} gets away from {company}.",
            "corrupted": "{date}: the will of {character} fails.",
            "gaveUp": "{date}: {character} gives up.",
            "restored": "{date}: {character} is restored.",
            {{SuccessionTemplate}},
            {{Sway.SwayScenario.SideTemplates}}
            "effectSkipped": "{date}: part of {anchor} comes to nothing for {subject}."
          },
          "characters": [
            { "id": "king", "name": "The king" },
            { "id": "heir", "name": "The heir" },
            { "id": "nephew", "name": "The nephew" },
            { "id": "villain", "name": "The villain" },
            { "id": "warden", "name": "The warden" }
          ],
          "companies": [
            { "id": "court", "name": "The court", "members": ["king", "heir", "nephew"], "at": "ashford" },
            { "id": "raiders", "name": "The raiders", "members": ["villain"], "at": "coldwell" },
            { "id": "grove", "name": "The grove", "members": ["warden"], "at": "dunmere" }
          ],
          "factions": [
            { "id": "realm", "name": "The realm", "disposition": 100, "members": ["king", "heir", "nephew"]{{(realmsLine.Length == 0 ? "" : ", " + realmsLine)}} },
            { "id": "horde", "name": "The horde", "disposition": -100, "members": ["villain"], "leader": "villain" },
            { "id": "woods", "name": "The woods", "disposition": 40, "members": ["warden"], "leader": "warden" }
          ],
          "endConditions": [
            { "kind": "date", "id": "deadline", "date": "30 September 3018", "template": "{date}: the deadline passes." }
          ]
        }
        """;

    /// <summary>Loads <paramref name="json"/> with <paramref name="anchors"/> beside <see cref="TestScenario.TravelMap"/>.</summary>
    public static Scenario Load(string json, params string[] anchors) =>
        TestScenario.Load(anchors.Length == 0 ? json : TestScenario.WithAnchors(json, anchors), TestScenario.TravelMap);

    /// <summary>An anchor effect that kills <paramref name="character"/> at the hands of the villain's company.</summary>
    public static string Kill(string character) =>
        $$"""{ "kind": "changeState", "character": "{{character}}", "state": "killed", "byCompanyOf": "{{(character == "villain" ? "king" : "villain")}}" }""";

    /// <summary>An anchor effect that makes <paramref name="character"/> leave Middle-earth: give up for good.</summary>
    public static string Leave(string character) =>
        $$"""{ "kind": "changeState", "character": "{{character}}", "state": "gaveUp", "forGood": true }""";

    /// <summary>An anchor that rolls on <paramref name="date"/> and always fires, applying <paramref name="effects"/>.</summary>
    public static string On(string date, string id, params string[] effects) =>
        Runs.EffectScenario.Anchor(id, string.Join(", ", effects), $$"""{ "kind": "dateWindow", "from": "{{date}}" }""");
}
