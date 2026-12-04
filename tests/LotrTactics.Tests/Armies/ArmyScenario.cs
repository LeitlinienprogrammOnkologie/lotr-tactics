using System.Globalization;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Scenarios;

namespace LotrTactics.Tests.Armies;

/// <summary>
/// Builds small scenarios with armies on <see cref="TestScenario.TravelMap"/>: Ashford, Brookend (a day and a half on
/// by road), Coldwell (a day beyond Brookend) and Dunmere. Two factions stand against each other: the west (good, +100)
/// and the east (evil, -100), neither with members, and a third, the hillfolk, is neutral (0). There are no characters,
/// so the ending rule never ends a run (a side no character has stood for never falls) and runs end on the date end
/// condition "deadline", on 30 September 3018, a week after the start on 23 September.
/// </summary>
internal static class ArmyScenario
{
    /// <summary>
    /// A scenario fielding <paramref name="armies"/> (see <see cref="Army"/>), with <paramref name="places"/> (see
    /// <see cref="Place"/>) giving places owners and fortifications. Either list left empty leaves its section out.
    /// <paramref name="ends"/> goes before the date end condition "deadline", so it must end in a comma.
    /// <paramref name="scouts"/>, if given, adds a company of one character (see <see cref="Scouts"/>);
    /// <paramref name="reach"/>, if given, sets the detection reach; and <paramref name="battles"/>, if given, is the
    /// <c>battles</c> section, braces and all (see <see cref="BattleSection"/>).
    /// </summary>
    public static string Json(
        string[]? armies = null, string[]? places = null, string ends = "", Scouts? scouts = null, decimal? reach = null, string? battles = null) =>
        $$"""
        {
          "name": "Army test",
          "calendar": "{{TestScenario.ShireCalendar}}",
          "map": "map.json",
          "start": "23 September 3018",
          {{TestScenario.Sides}}
          "templates": {
            "start": "{date}: the run starts.",
            "departure": "{date}: {company} set out from {from} for {to}.",
            "arrival": "{date}: {company} arrive at {place}.",
            "armyDeparture": "{date}: {army} march from {from} for {to}.",
            "armyArrival": "{date}: {army} arrive at {place}.",
            "battleBegins": "{date}: battle is joined at {place}.",
            "siegeBegins": "{date}: the siege of {place} begins.",
            "battleEnds": "{date}: the battle at {place} ends after {days} days; the good side lost {losses:good} and the evil side {losses:evil}.",
            "armyDestroyed": "{date}: {army} are destroyed at {place}.",
            "armyRetreats": "{date}: {army} fall back from {from} to {to}.",
            "armyRouts": "{date}: {army} break and scatter at {place}.",
            "killedInBattle": "{date}: {character} falls fighting {army} at {place}.",
            "takenInBattle": "{date}: {character} is taken by {army} at {place}.",
            "placeCaptured": "{date}: {army} take {place} for {faction}.",
            "armySightingAtPlace": "{date}: {searcher} sight {army}, {strength} strong, at {place}.",
            "armySightingOnRoute": "{date}: {searcher} sight {army}, {strength} strong, between {from} and {to}.",
            "encounterAtPlace": "{date}: {searcher} fall upon {company} at {place}.",
            "encounterOnRoute": "{date}: {searcher} fall upon {company} between {from} and {to}.",
            "subdued": "{date}: {character} is taken by {company}.",
            "killed": "{date}: {character} is killed by {company}.",
            "escape": "{date}: {character} gets away from {company}.",
            "sightingAtPlace": "{date}: {searcher} sight {company} at {place}.",
            "sightingOnRoute": "{date}: {searcher} sight {company} between {from} and {to}."
          },
          "factions": [
            { "id": "west", "name": "The West", "members": [{{scouts?.MemberOf("west")}}], "disposition": 100 },
            { "id": "east", "name": "The East", "members": [{{scouts?.MemberOf("east")}}], "disposition": -100 },
            { "id": "hillfolk", "name": "The Hillfolk", "members": [{{scouts?.MemberOf("hillfolk")}}], "disposition": 0 }
          ],
          {{scouts?.Json}}
          {{DetectionSection(reach)}}
          {{BattlesSection(battles)}}
          {{Section("places", places)}}
          {{Section("armies", armies)}}
          "endConditions": [
            {{ends}}
            { "kind": "date", "id": "deadline", "date": "30 September 3018", "template": "{date}: the deadline passes." }
          ]
        }
        """;

    /// <summary>
    /// An army of <paramref name="faction"/> at <paramref name="at"/>, named after its id ("riders" is "The riders"). A
    /// <paramref name="goes"/> of null gives it no goals; otherwise it strives to reach that place.
    /// </summary>
    public static string Army(
        string id, string faction, string at, int strength = 1000, double morale = 80, decimal marchPace = 1, string? goes = null) =>
        $$"""
        {
          "id": "{{id}}", "name": "The {{id}}", "faction": "{{faction}}", "strength": {{strength}}, "morale": {{morale.ToString(CultureInfo.InvariantCulture)}},
          "at": "{{at}}", "marchPace": {{marchPace.ToString(CultureInfo.InvariantCulture)}},
          "goals": [{{(goes is null ? "" : $$"""{ "kind": "reachPlace", "place": "{{goes}}", "weight": 1 }""")}}]
        }
        """;

    /// <summary>
    /// What the scenario says about <paramref name="place"/>: its <paramref name="owner"/>, if any, and its
    /// <paramref name="fortifications"/>.
    /// </summary>
    public static string Place(string place, string? owner = null, int fortifications = 0) =>
        owner is null
            ? $$"""{ "place": "{{place}}", "fortifications": {{fortifications}} }"""
            : $$"""{ "place": "{{place}}", "owner": "{{owner}}", "fortifications": {{fortifications}} }""";

    /// <summary>
    /// A "battles" section: the casualty rate, the noise on casualties, the morale lost for losing the whole strength,
    /// and the morale below which an army breaks and below which it routs. Unlike the scenario defaults, both thresholds
    /// are 0 unless given, so armies fight on until one side is destroyed.
    /// </summary>
    public static string BattleSection(
        double casualtyRate = 0.1, double noise = 0.2, double moraleLoss = 100, double breakThreshold = 0, double routThreshold = 0) =>
        string.Create(
            CultureInfo.InvariantCulture,
            $"{{ \"casualtyRate\": {casualtyRate}, \"noise\": {noise}, \"moraleLoss\": {moraleLoss}, \"breakThreshold\": {breakThreshold}, \"routThreshold\": {routThreshold} }}");

    /// <summary>
    /// A company "scouts" (named "The scouts") of one character, the scout, in <paramref name="Faction"/>, at
    /// <paramref name="At"/>, with the given perception and stealth and every other rating 5. A <paramref name="Goes"/>
    /// of null gives the scout no goals; otherwise they strive to reach that place.
    /// </summary>
    public sealed record Scouts(string Faction, string At, int Perception = 5, int Stealth = 5, string? Goes = null)
    {
        /// <summary>The scout's id, quoted, if they are in <paramref name="faction"/>.</summary>
        public string MemberOf(string faction) => string.Equals(faction, Faction, StringComparison.Ordinal) ? "\"scout\"" : "";

        /// <summary>The characters and companies sections.</summary>
        public string Json =>
            $$"""
            "characters": [ {
              "id": "scout", "name": "The scout",
              "goals": [{{(Goes is null ? "" : $$"""{ "kind": "reachPlace", "place": "{{Goes}}", "weight": 1 }""")}}],
              "ratings": { "perception": {{Perception}}, "stealth": {{Stealth}} }
            } ],
            "companies": [ { "id": "scouts", "name": "The scouts", "members": ["scout"], "at": "{{At}}" } ],
            """;
    }

    /// <summary>Loads <paramref name="json"/> beside <see cref="TestScenario.TravelMap"/>.</summary>
    public static Scenario Load(string json) => TestScenario.Load(json, TestScenario.TravelMap);

    /// <summary>Loads <paramref name="json"/> beside <see cref="TestScenario.TravelMap"/> with Brookend as an edge place.</summary>
    public static Scenario LoadWithEdge(string json) =>
        TestScenario.Load(json, TestScenario.Replace(TestScenario.TravelMap, "\"name\": \"Brookend\"", "\"name\": \"Brookend\", \"edge\": true"));

    private static string DetectionSection(decimal? reach) =>
        reach is null ? "" : $"\"detection\": {{ \"reach\": {reach.Value.ToString(CultureInfo.InvariantCulture)} }},";

    private static string BattlesSection(string? battles) => battles is null ? "" : $"\"battles\": {battles},";

    private static string Section(string key, string[]? entries) =>
        entries is null or [] ? "" : $"\"{key}\": [ {string.Join(", ", entries)} ],";
}
