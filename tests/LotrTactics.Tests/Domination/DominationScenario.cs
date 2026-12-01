using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Runs;
using LotrTactics.Tests.Scenarios;

namespace LotrTactics.Tests.Domination;

/// <summary>
/// A scenario for domination (spec "Domination"), on <see cref="TestScenario.TravelMap"/>: Ashford, Brookend (a day and a
/// half on by road), Coldwell (a day beyond Brookend) and Dunmere (three days from Ashford through the forest). Three
/// factions:
/// <list type="bullet">
/// <item>The realm (good, +80): the king and his guard, who wait at Ashford as the court. The king starts dominated by
/// the counsellor unless the test says otherwise.</item>
/// <item>The horde (evil, -80): the counsellor, who waits at Ashford alone as the counsel.</item>
/// <item>The woods (neutral, +40): the warden, who waits at Dunmere as the grove.</item>
/// </list>
/// No faction has a leader unless the test gives it one (<see cref="Led"/>). Nobody has a goal unless the test gives
/// them one (<see cref="WithGoal"/>), and nobody hunts anybody, so nobody moves or falls upon anybody unless the test
/// says so, and the run ends on 30 September 3018, a week after the start. It has every template a change of state, an
/// army, a succession or a change of side can need, and the template for a domination ending
/// (<see cref="DominationEndsTemplate"/>).
/// </summary>
internal static class DominationScenario
{
    public const string Realm = "realm";

    public const string Horde = "horde";

    public const string Woods = "woods";

    /// <summary>The king's domination as the scenario writes it, which tests can replace.</summary>
    public const string KingsDomination = "\"dominatedBy\": \"counsellor\"";

    /// <summary>The template for a domination ending as the scenario writes it.</summary>
    public const string DominationEndsTemplate = "\"dominationEnds\": \"{date}: {character} is freed from the hold of {dominator}.\"";

    public static string Json(string kingsDomination = KingsDomination) =>
        $$"""
        {
          "name": "Domination test",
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
            {{DominationEndsTemplate}},
            "succession": "{date}: {character} now leads {faction}.",
            {{Sway.SwayScenario.SideTemplates}}
            {{EffectScenario.Templates}}
            "armyDeparture": "{date}: {army} march from {from} for {to}.",
            "armyArrival": "{date}: {army} arrive at {place}.",
            "armyLeaderless": "{date}: {army} go on without {character}.",
            "armyAppears": "{date}: {army} appear at {place}.",
            "battleBegins": "{date}: battle is joined at {place}.",
            "battleEnds": "{date}: the battle at {place} ends after {days} days; the good side lost {goodLosses} and the evil side {evilLosses}.",
            "armyDestroyed": "{date}: {army} are destroyed at {place}.",
            "armyRetreats": "{date}: {army} fall back from {from} to {to}.",
            "armyRouts": "{date}: {army} break and scatter at {place}.",
            "killedInBattle": "{date}: {character} falls fighting {army} at {place}.",
            "takenInBattle": "{date}: {character} is taken by {army} at {place}.",
            "placeCaptured": "{date}: {army} take {place} for {faction}.",
            "armySightingAtPlace": "{date}: {searcher} sight {army}, {strength} strong, at {place}.",
            "armySightingOnRoute": "{date}: {searcher} sight {army}, {strength} strong, between {from} and {to}."
          },
          "characters": [
            { "id": "king", "name": "The king"{{(kingsDomination.Length == 0 ? "" : ", " + kingsDomination)}} },
            { "id": "guard", "name": "The guard" },
            { "id": "counsellor", "name": "The counsellor" },
            { "id": "warden", "name": "The warden" }
          ],
          "companies": [
            { "id": "court", "name": "The court", "members": ["king", "guard"], "at": "ashford" },
            { "id": "counsel", "name": "The counsel", "members": ["counsellor"], "at": "ashford" },
            { "id": "grove", "name": "The grove", "members": ["warden"], "at": "dunmere" }
          ],
          "factions": [
            { "id": "realm", "name": "The realm", "members": ["king", "guard"], "disposition": 80 },
            { "id": "horde", "name": "The horde", "members": ["counsellor"], "disposition": -80 },
            { "id": "woods", "name": "The woods", "members": ["warden"], "disposition": 40 }
          ],
          "endConditions": [
            { "kind": "date", "id": "deadline", "date": "30 September 3018", "template": "{date}: the deadline passes." }
          ]
        }
        """;

    /// <summary>Loads <paramref name="json"/> with <paramref name="anchors"/> beside <see cref="TestScenario.TravelMap"/>.</summary>
    public static Scenario Load(string json, params string[] anchors) =>
        TestScenario.Load(anchors.Length == 0 ? json : TestScenario.WithAnchors(json, anchors), TestScenario.TravelMap);

    /// <summary><paramref name="json"/> with <paramref name="what"/> replaced by <paramref name="with"/>, which must be there.</summary>
    public static string Replace(string json, string what, string with) =>
        json.Contains(what, StringComparison.Ordinal)
            ? json.Replace(what, with, StringComparison.Ordinal)
            : throw new ArgumentException($"The scenario has no {what} to replace.", nameof(json));

    /// <summary>
    /// <paramref name="json"/> in which <paramref name="character"/>, whose entry the scenario writes with nothing after
    /// their name, strives to reach <paramref name="place"/>.
    /// </summary>
    public static string WithGoal(string json, string character, string place) =>
        Replace(
            json,
            $"{{ \"id\": \"{character}\", \"name\": \"The {character}\"",
            $"{{ \"id\": \"{character}\", \"name\": \"The {character}\", \"goals\": [ {{ \"kind\": \"reachPlace\", \"place\": \"{place}\", \"weight\": 1 }} ]");

    /// <summary>
    /// <paramref name="json"/> in which <paramref name="faction"/> is led by <paramref name="leader"/>, with the
    /// <c>sway</c> section setting the leader's pull to <paramref name="pull"/> a day.
    /// </summary>
    public static string Led(string json, string faction, string leader, int pull)
    {
        json = Replace(json, $"{{ \"id\": \"{faction}\",", $"{{ \"id\": \"{faction}\", \"leader\": \"{leader}\",");
        return Replace(json, "\"start\": \"23 September 3018\",", $"\"start\": \"23 September 3018\",\n  \"sway\": {{ \"leaderPull\": {pull} }},");
    }

    /// <summary>An anchor that rolls on <paramref name="date"/> and always fires, applying <paramref name="effects"/>.</summary>
    public static string On(string date, string id, params string[] effects) =>
        EffectScenario.Anchor(id, string.Join(", ", effects), $$"""{ "kind": "dateWindow", "from": "{{date}}" }""");

    /// <summary>An anchor effect that changes <paramref name="character"/>'s state to <paramref name="state"/>.</summary>
    public static string ChangeState(string character, string state, string? byCompanyOf = null) =>
        byCompanyOf is null
            ? $$"""{ "kind": "changeState", "character": "{{character}}", "state": "{{state}}" }"""
            : $$"""{ "kind": "changeState", "character": "{{character}}", "state": "{{state}}", "byCompanyOf": "{{byCompanyOf}}" }""";

    /// <summary>An anchor effect that puts <paramref name="character"/> at <paramref name="place"/>.</summary>
    public static string Move(string character, string place) =>
        $$"""{ "kind": "moveCharacter", "character": "{{character}}", "place": "{{place}}" }""";
}
