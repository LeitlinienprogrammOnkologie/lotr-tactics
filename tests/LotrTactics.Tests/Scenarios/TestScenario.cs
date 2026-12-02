using System.Globalization;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Build;

namespace LotrTactics.Tests.Scenarios;

/// <summary>Writes a scenario file for one test into a fresh temporary directory and loads it.</summary>
internal static class TestScenario
{
    /// <summary>The Shire calendar from the repo's data, as a path a scenario file can reference.</summary>
    public static string ShireCalendar { get; } = RepoPaths.At("data", "calendars", "shire-reckoning.json").Replace('\\', '/');

    /// <summary>
    /// The sides every test scenario declares unless it says otherwise (spec "Sides and hostility"): good and evil, hostile
    /// to each other, each named as its id, so that reports print "good side" and "evil side". See <see cref="SidesJson"/>.
    /// </summary>
    public static string Sides { get; } = SidesJson();

    /// <summary><see cref="Sides"/> with each side's template for a faction joining it, for a scenario that can move a disposition.</summary>
    public static string JoinableSides { get; } = SidesJson(joins: true);

    /// <summary>
    /// The <c>"sides"</c> and <c>"hostility"</c> of a test scenario, each followed by a comma: good and evil, hostile to
    /// each other, with the template for a faction joining each side if <paramref name="joins"/>, and for each side
    /// winning if <paramref name="goodWins"/> or <paramref name="evilWins"/>. A side's templates are written
    /// <c>"templates":{</c>, with no space, so that helpers that add to a scenario's <c>"templates": {</c> leave them be.
    /// </summary>
    public static string SidesJson(bool joins = false, bool goodWins = false, bool evilWins = false) =>
        $$"""
        "sides": [
            { "id": "good", "name": "good"{{SideTemplates(joins ? "{date}: {faction} join the good side." : null, goodWins ? "{date}: the good side wins." : null)}} },
            { "id": "evil", "name": "evil"{{SideTemplates(joins ? "{date}: {faction} join the evil side." : null, evilWins ? "{date}: the evil side wins." : null)}} }
          ],
          "hostility": [ ["good", "evil"] ],
        """;

    /// <summary>A scenario on the Shire calendar with one date end condition, for tests that vary only the dates.</summary>
    public static string Json(string start, string end) =>
        $$"""
        {
          "name": "Test scenario",
          "calendar": "{{ShireCalendar}}",
          "start": "{{start}}",
          {{Sides}}
          "templates": { "start": "{date}: the run starts." },
          "endConditions": [
            { "kind": "date", "id": "deadline", "date": "{{end}}", "template": "{date}: the deadline passes." }
          ]
        }
        """;

    /// <summary>
    /// Ashford and Brookend are a day and a half apart. From Brookend, Coldwell is one day further on, while Dunmere
    /// lies off the way. The walk from Ashford to Coldwell by way of Dunmere takes five days.
    /// </summary>
    public const string TravelMap =
        """
        {
          "name": "Test map",
          "places": [
            { "id": "ashford", "name": "Ashford" },
            { "id": "brookend", "name": "Brookend" },
            { "id": "coldwell", "name": "Coldwell" },
            { "id": "dunmere", "name": "Dunmere" }
          ],
          "routes": [
            { "id": "ashford-dunmere", "between": ["ashford", "dunmere"], "travelDays": 3, "terrain": "forest", "danger": 2 },
            { "id": "ashford-brookend", "between": ["ashford", "brookend"], "travelDays": 1.5, "terrain": "road", "danger": 0 },
            { "id": "brookend-coldwell", "between": ["brookend", "coldwell"], "travelDays": 1, "terrain": "road", "danger": 0 },
            { "id": "dunmere-coldwell", "between": ["dunmere", "coldwell"], "travelDays": 2, "terrain": "marsh", "danger": 1 }
          ]
        }
        """;

    /// <summary>
    /// A scenario on <see cref="TravelMap"/> (to be written beside it as map.json) whose company "walkers" of the
    /// walker and the friend starts at Ashford. A goal place of null means no goal. <paramref name="ends"/> goes before
    /// the date end condition "deadline", so it must end in a comma. With <paramref name="withLoner"/>, the loner is a
    /// company of one at Dunmere with no goals.
    /// </summary>
    public static string TravelJson(
        string? walkerGoes, string? friendGoes = null, double friendsWeight = 1, string ends = "", bool withLoner = false) =>
        $$"""
        {
          "name": "Travel test",
          "calendar": "{{ShireCalendar}}",
          "map": "map.json",
          "start": "23 September 3018",
          {{Sides}}
          "templates": {
            "start": "{date}: the run starts.",
            "effectSkipped": "{date}: part of {anchor} comes to nothing for {subject}.",
            "departure": "{date}: {company} set out from {from} for {to}.",
            "arrival": "{date}: {company} arrive at {place}."
          },
          "characters": [
            { "id": "walker", "name": "The walker", "goals": [{{Goal(walkerGoes, 1)}}] },
            { "id": "friend", "name": "The friend", "goals": [{{Goal(friendGoes, friendsWeight)}}] }
            {{(withLoner ? """, { "id": "loner", "name": "The loner" }""" : "")}}
          ],
          "companies": [
            { "id": "walkers", "name": "The walkers", "members": ["walker", "friend"], "at": "ashford" }
            {{(withLoner ? """, { "id": "alone", "name": "The loner alone", "members": ["loner"], "at": "dunmere" }""" : "")}}
          ],
          "endConditions": [
            {{ends}}
            { "kind": "date", "id": "deadline", "date": "30 October 3018", "template": "{date}: the deadline passes." }
          ]
        }
        """;

    /// <summary>A "reaches" end condition with the id "reached".</summary>
    public static string Reaches(string character, string place) =>
        $$"""{ "kind": "reaches", "id": "reached", "character": "{{character}}", "place": "{{place}}", "template": "{date}: {character} has reached {place}." }""";

    /// <summary>
    /// Loads <paramref name="json"/> as scenario.json, with an "anchors" list holding <paramref name="anchors"/> if any are
    /// given (<see cref="WithAnchors"/>). If <paramref name="map"/> is given, it is written beside it as map.json, which
    /// the scenario can reference as <c>"map": "map.json"</c>.
    /// </summary>
    public static Scenario Load(string json, string? map = null, params string[] anchors) =>
        LoadWithFiles(anchors.Length == 0 ? json : WithAnchors(json, anchors), map);

    /// <summary>
    /// Loads <paramref name="json"/> as scenario.json, with <paramref name="map"/> beside it as map.json if it is given,
    /// and each of <paramref name="files"/> beside it under its name, such as an incidents file.
    /// </summary>
    public static Scenario LoadWithFiles(string json, string? map, params (string Name, string Text)[] files)
    {
        var directory = Directory.CreateTempSubdirectory("lotr-tactics-test-");
        try
        {
            string path = Path.Combine(directory.FullName, "scenario.json");
            File.WriteAllText(path, json);
            if (map is not null)
            {
                File.WriteAllText(Path.Combine(directory.FullName, "map.json"), map);
            }

            foreach (var (name, text) in files)
            {
                File.WriteAllText(Path.Combine(directory.FullName, name), text);
            }

            return ScenarioFile.Load(path);
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    /// <summary>Adds an "anchors" list holding <paramref name="anchors"/> to a scenario such as <see cref="TravelJson"/>.</summary>
    public static string WithAnchors(string json, params string[] anchors) =>
        json.Replace("\"endConditions\": [", $"\"anchors\": [ {string.Join(", ", anchors)} ],\n  \"endConditions\": [", StringComparison.Ordinal);

    /// <summary><paramref name="json"/> with <paramref name="what"/> replaced by <paramref name="with"/>, which must be there.</summary>
    public static string Replace(string json, string what, string with) =>
        json.Contains(what, StringComparison.Ordinal)
            ? json.Replace(what, with, StringComparison.Ordinal)
            : throw new ArgumentException($"The scenario has no {what} to replace.", nameof(json));

    /// <summary>
    /// An anchor (<see cref="Runs.EffectScenario.Anchor"/>) that rolls on <paramref name="date"/> and always fires,
    /// applying <paramref name="effects"/>.
    /// </summary>
    public static string On(string date, string id, params string[] effects) =>
        Runs.EffectScenario.Anchor(id, string.Join(", ", effects), $$"""{ "kind": "dateWindow", "from": "{{date}}" }""");

    private static string SideTemplates(string? joins, string? wins) =>
        joins is null && wins is null
            ? ""
            : $", \"templates\":{{ {string.Join(", ", new[] { ("joins", joins), ("wins", wins) }.Where(t => t.Item2 is not null).Select(t => $"\"{t.Item1}\": \"{t.Item2}\""))} }}";

    private static string Goal(string? place, double weight) =>
        place is null ? "" : $$"""{ "kind": "reachPlace", "place": "{{place}}", "weight": {{weight.ToString(CultureInfo.InvariantCulture)}} }""";
}
