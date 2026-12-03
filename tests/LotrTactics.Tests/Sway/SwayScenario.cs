using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Armies;
using LotrTactics.Tests.Runs;
using LotrTactics.Tests.Scenarios;

namespace LotrTactics.Tests.Sway;

/// <summary>
/// Builds small scenarios for swaying (design §5, §8) on <see cref="TestScenario.TravelMap"/>, with three factions: the
/// west (good, +80 unless the test says otherwise), the east (evil, -80) and the woodfolk (neutral, +40). Each has one
/// member, a company of one with no goals, so nobody moves or meets anybody: the warden of the west waits at Ashford,
/// the raider of the east at Coldwell and the elder of the woodfolk at Dunmere. Runs end on the date end condition
/// "deadline", on 30 September 3018, a week after the start on 23 September. The scenario has the templates for a
/// change of side (<see cref="SideTemplates"/>) unless the test leaves them out, and every template an anchor's effects
/// can need (<see cref="EffectScenario.Templates"/>). No faction has a leader unless the test gives it one
/// (<see cref="Led"/>), and the scenario has no <c>sway</c> section unless the test adds one (<see cref="WithSway"/>). A
/// test can give factions places they care about, and field armies (<see cref="ArmyScenario.Army"/>) with the templates
/// they need (<see cref="ArmyTemplates"/>): Brookend is the one place where no character stands, so armies there put no
/// one at risk.
/// </summary>
internal static class SwayScenario
{
    public const string West = "west";

    public const string East = "east";

    public const string Woodfolk = "woodfolk";

    /// <summary>
    /// The scenario's template for a faction falling back to neutral. A faction joining a side is that side's own template
    /// (<see cref="TestScenario.JoinableSides"/>), which a scenario with these needs too.
    /// </summary>
    public const string SideTemplates =
        """
        "fallsBackToNeutral": "{date}: {faction} fall back to neutral.",
        """;

    /// <summary>Where a load error names each template for a change of side: each side's joins, then falling back to neutral.</summary>
    public static readonly IReadOnlyList<string> SideTemplateKeys = ["sides[0].templates.joins", "sides[1].templates.joins", "templates.fallsBackToNeutral"];

    /// <summary><paramref name="json"/>, which has the templates for a change of side, without the one <paramref name="key"/> names (<see cref="SideTemplateKeys"/>).</summary>
    public static string WithoutSideTemplate(string json, string key) =>
        key switch
        {
            "sides[0].templates.joins" => TestScenario.Replace(json, """, "templates":{ "joins": "{date}: {faction} join the good side." }""", ""),
            "sides[1].templates.joins" => TestScenario.Replace(json, """, "templates":{ "joins": "{date}: {faction} join the evil side." }""", ""),
            "templates.fallsBackToNeutral" => TestScenario.Replace(json, SideTemplates.Trim(), ""),
            _ => throw new ArgumentOutOfRangeException(nameof(key), key, "No such template for a change of side."),
        };

    /// <summary>The templates a scenario with armies needs: marching, battles, captures and characters falling in battle.</summary>
    public const string ArmyTemplates =
        """
        "armyDeparture": "{date}: {army} march from {from} for {to}.",
            "armyArrival": "{date}: {army} arrive at {place}.",
            "battleBegins": "{date}: battle is joined at {place}.",
            "battleEnds": "{date}: the battle at {place} ends after {days} days; the good side lost {losses:good} and the evil side {losses:evil}.",
            "armyDestroyed": "{date}: {army} are destroyed at {place}.",
            "armyRetreats": "{date}: {army} fall back from {from} to {to}.",
            "armyRouts": "{date}: {army} break and scatter at {place}.",
            "killedInBattle": "{date}: {character} falls fighting {army} at {place}.",
            "takenInBattle": "{date}: {character} is taken by {army} at {place}.",
            "placeCaptured": "{date}: {army} take {place} for {faction}.",
            "armySightingAtPlace": "{date}: {searcher} sight {army}, {strength} strong, at {place}.",
            "armySightingOnRoute": "{date}: {searcher} sight {army}, {strength} strong, between {from} and {to}.",
        """;

    /// <summary>
    /// The scenario, with the factions' starting dispositions, those in <paramref name="fixedFactions"/> fixed, and the
    /// templates for a change of side unless <paramref name="sideTemplates"/> is false. <paramref name="cares"/> gives
    /// factions the places they care about, and <paramref name="armies"/> (each an <see cref="ArmyScenario.Army"/>), if
    /// given, are fielded with <see cref="ArmyTemplates"/>. <paramref name="battles"/>, if given, is the <c>battles</c>
    /// section, braces and all.
    /// </summary>
    public static string Json(
        int west = 80,
        int east = -80,
        int woodfolk = 40,
        string[]? fixedFactions = null,
        bool sideTemplates = true,
        (string Faction, string[] Places)[]? cares = null,
        string[]? armies = null,
        string? battles = null) =>
        $$"""
        {
          "name": "Sway test",
          "calendar": "{{TestScenario.ShireCalendar}}",
          "map": "map.json",
          "start": "23 September 3018",
          {{(sideTemplates ? TestScenario.JoinableSides : TestScenario.Sides)}}
          "templates": {
            "start": "{date}: the run starts.",
            {{(sideTemplates ? SideTemplates : "")}}
            {{(armies is null ? "" : ArmyTemplates)}}
            {{EffectScenario.Templates}}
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
            { "id": "west", "name": "The West", "members": ["warden"], "disposition": {{west}}{{Fixed(West, fixedFactions)}}{{Cares(West, cares)}} },
            { "id": "east", "name": "The East", "members": ["raider"], "disposition": {{east}}{{Fixed(East, fixedFactions)}}{{Cares(East, cares)}} },
            { "id": "woodfolk", "name": "The Woodfolk", "members": ["elder"], "disposition": {{woodfolk}}{{Fixed(Woodfolk, fixedFactions)}}{{Cares(Woodfolk, cares)}} }
          ],
          "characters": [
            { "id": "warden", "name": "The warden" },
            { "id": "raider", "name": "The raider" },
            { "id": "elder", "name": "The elder" }
          ],
          "companies": [
            { "id": "wardens", "name": "The wardens", "members": ["warden"], "at": "ashford" },
            { "id": "raiders", "name": "The raiders", "members": ["raider"], "at": "coldwell" },
            { "id": "elders", "name": "The elders", "members": ["elder"], "at": "dunmere" }
          ],
          {{(armies is null ? "" : $"\"armies\": [ {string.Join(", ", armies)} ],")}}
          {{(battles is null ? "" : $"\"battles\": {battles},")}}
          "endConditions": [
            { "kind": "date", "id": "deadline", "date": "30 September 3018", "template": "{date}: the deadline passes." }
          ]
        }
        """;

    /// <summary>Loads <paramref name="json"/> beside <see cref="TestScenario.TravelMap"/>, with <paramref name="anchors"/>.</summary>
    public static Scenario Load(string json, params string[] anchors) => TestScenario.Load(json, TestScenario.TravelMap, anchors);

    /// <summary>The one member of each faction: the warden of the west, the raider of the east and the elder of the woodfolk.</summary>
    public static string MemberOf(string faction) =>
        faction switch
        {
            West => "warden",
            East => "raider",
            Woodfolk => "elder",
            _ => throw new ArgumentOutOfRangeException(nameof(faction), faction, "The sway scenario has no such faction."),
        };

    /// <summary>
    /// <paramref name="json"/> in which each of <paramref name="factions"/> is led by its one member
    /// (<see cref="MemberOf"/>), with the template for a succession.
    /// </summary>
    public static string Led(string json, params string[] factions)
    {
        foreach (string faction in factions)
        {
            string members = $"\"members\": [\"{MemberOf(faction)}\"], \"disposition";
            json = TestScenario.Replace(json, members, $"\"members\": [\"{MemberOf(faction)}\"], \"leader\": \"{MemberOf(faction)}\", \"disposition");
        }

        return TestScenario.Replace(
            json,
            "\"start\": \"{date}: the run starts.\",",
            "\"start\": \"{date}: the run starts.\",\n    \"succession\": \"{date}: {character} now leads {faction}.\",");
    }

    /// <summary>
    /// <paramref name="json"/>, a scenario starting on 23 September 3018, with the <c>sway</c> section
    /// <c>{ <paramref name="sway"/> }</c>.
    /// </summary>
    public static string WithSway(string json, string sway) =>
        TestScenario.Replace(json, "\"start\": \"23 September 3018\",", $"\"start\": \"23 September 3018\",\n  \"sway\": {{ {sway} }},");

    /// <summary>An anchor effect that changes <paramref name="character"/>'s state to <paramref name="state"/>.</summary>
    public static string ChangeState(string character, string state) =>
        $$"""{ "kind": "changeState", "character": "{{character}}", "state": "{{state}}" }""";

    /// <summary>An anchor effect that corrupts <paramref name="character"/> to the side with the id <paramref name="side"/>.</summary>
    public static string Corrupt(string character, string side) =>
        $$"""{ "kind": "changeState", "character": "{{character}}", "state": "corrupted", "side": "{{side}}" }""";

    /// <summary>An anchor effect that has the raider's company take <paramref name="character"/> captive.</summary>
    public static string Capture(string character) =>
        $$"""{ "kind": "changeState", "character": "{{character}}", "state": "subdued", "byCompanyOf": "raider" }""";

    /// <summary>
    /// An anchor (<see cref="EffectScenario.Anchor"/>) that always fires, on <paramref name="day"/> of September 3018
    /// unless <paramref name="preconditions"/> say otherwise, with <paramref name="effects"/>.
    /// </summary>
    public static string Anchor(string id, string effects, int day = 23, string? preconditions = null) =>
        EffectScenario.Anchor(id, effects, preconditions ?? $$"""{ "kind": "dateWindow", "from": "{{day}} September 3018", "to": "{{day}} September 3018" }""");

    /// <summary>
    /// A shift-a-disposition effect: <paramref name="faction"/>'s disposition toward the good side moves by
    /// <paramref name="by"/>, toward it for more than 0 and away from it for less, so the other way toward the evil side.
    /// </summary>
    public static string Shift(string faction, int by) =>
        by < 0
            ? $$"""{ "kind": "shiftDisposition", "faction": "{{faction}}", "awayFrom": "good", "by": {{-by}} }"""
            : $$"""{ "kind": "shiftDisposition", "faction": "{{faction}}", "toward": "good", "by": {{by}} }""";

    /// <summary>A precondition that <paramref name="faction"/> is on <paramref name="side"/>: "good", "evil" or "neutral".</summary>
    public static string OnSide(string faction, string side) =>
        $$"""{ "kind": "onSide", "faction": "{{faction}}", "side": "{{side}}" }""";

    private static string Fixed(string faction, string[]? fixedFactions) =>
        fixedFactions is not null && fixedFactions.Contains(faction, StringComparer.Ordinal) ? ", \"fixed\": true" : "";

    private static string Cares(string faction, (string Faction, string[] Places)[]? cares) =>
        cares?.FirstOrDefault(c => string.Equals(c.Faction, faction, StringComparison.Ordinal)).Places is { } places
            ? $", \"cares\": [{string.Join(", ", places.Select(p => $"\"{p}\""))}]"
            : "";
}
