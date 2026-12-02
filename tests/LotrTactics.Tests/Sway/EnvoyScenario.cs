using System.Globalization;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Runs;
using LotrTactics.Tests.Scenarios;

namespace LotrTactics.Tests.Sway;

/// <summary>
/// Builds small scenarios for envoys (design §8, spec "Envoys") on <see cref="TestScenario.TravelMap"/>, with the three
/// factions of a <see cref="SwayScenario"/>, each led by a member who waits at their place with no goals: the west (good,
/// +80) by the warden at Ashford, the east (evil, -80) by the raider at Coldwell, and the woodfolk (neutral, +40 unless the
/// test says otherwise) by the elder at Dunmere. The test adds envoys and anyone else as <see cref="Member"/>s, each a
/// company of one. Everyone's persuasion is 5 unless the test says otherwise. Contests are steep (a steepness of 2), so
/// ratings 5 or more points apart settle a contest all but surely, and leaders don't pull (a <c>sway.leaderPull</c> of
/// 0), so only envoys move dispositions. Runs end on the date end condition "deadline", on 30
/// September 3018, a week after the start on 23 September. The scenario has the templates for a change of side, a
/// succession and every effect an anchor can have (<see cref="EffectScenario.Templates"/>).
/// </summary>
internal static class EnvoyScenario
{
    public const string West = SwayScenario.West;

    public const string East = SwayScenario.East;

    public const string Woodfolk = SwayScenario.Woodfolk;

    /// <summary>
    /// The scenario, with <paramref name="members"/> added to their factions. The woodfolk start at
    /// <paramref name="woodfolk"/>, with a <c>"resistance"</c> of <paramref name="resistance"/> unless it is null, and
    /// are led by the elder unless <paramref name="woodfolkLed"/> is false. The factions in <paramref name="fixedFactions"/>
    /// are fixed. <paramref name="sway"/>, unless null, is what the scenario's <c>"sway"</c> section holds besides its
    /// leader's pull of 0.
    /// </summary>
    public static string Json(
        IReadOnlyList<Member> members,
        int woodfolk = 40,
        int? resistance = null,
        string? sway = null,
        bool woodfolkLed = true,
        string[]? fixedFactions = null,
        bool sideTemplates = true)
    {
        List<Member> everyone =
        [
            new("warden", West, "ashford"),
            new("raider", East, "coldwell"),
            new("elder", Woodfolk, "dunmere"),
            .. members,
        ];
        return $$"""
            {
              "name": "Envoy test",
              "calendar": "{{TestScenario.ShireCalendar}}",
              "map": "map.json",
              "start": "23 September 3018",
              {{(sideTemplates ? TestScenario.JoinableSides : TestScenario.Sides)}}
              "templates": {
                "start": "{date}: the run starts.",
                {{(sideTemplates ? SwayScenario.SideTemplates : "")}}
                {{EffectScenario.Templates}}
                "succession": "{date}: {character} now leads {faction}.",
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
                { "id": "west", "name": "The West", "members": [{{MembersOf(West)}}], "disposition": 80, "leader": "warden"{{Fixed(West)}} },
                { "id": "east", "name": "The East", "members": [{{MembersOf(East)}}], "disposition": -80, "leader": "raider"{{Fixed(East)}} },
                { "id": "woodfolk", "name": "The Woodfolk", "members": [{{MembersOf(Woodfolk)}}], "disposition": {{woodfolk}}{{(woodfolkLed ? ", \"leader\": \"elder\"" : "")}}{{(resistance is { } r ? $", \"resistance\": {r}" : "")}}{{Fixed(Woodfolk)}} }
              ],
              "characters": [
                {{string.Join(",\n    ", everyone.Select(m => m.CharacterJson))}}
              ],
              "companies": [
                {{string.Join(",\n    ", everyone.Select(m => m.CompanyJson))}}
              ],
              "contests": { "steepness": 2 },
              "sway": { "leaderPull": 0{{(string.IsNullOrEmpty(sway) ? "" : ", " + sway)}} },
              "endConditions": [
                { "kind": "date", "id": "deadline", "date": "30 September 3018", "template": "{date}: the deadline passes." }
              ]
            }
            """;

        string MembersOf(string faction) =>
            string.Join(", ", everyone.Where(m => m.Faction == faction).Select(m => $"\"{m.Id}\""));

        string Fixed(string faction) =>
            fixedFactions is not null && fixedFactions.Contains(faction, StringComparer.Ordinal) ? ", \"fixed\": true" : "";
    }

    /// <summary>Loads <paramref name="json"/> beside <see cref="TestScenario.TravelMap"/>, with <paramref name="anchors"/>.</summary>
    public static Scenario Load(string json, params string[] anchors) => SwayScenario.Load(json, anchors);

    /// <summary>A goal to sway <paramref name="faction"/>, with <paramref name="weight"/>.</summary>
    public static string SwayGoal(string faction, double weight = 1) =>
        string.Create(CultureInfo.InvariantCulture, $$"""{ "kind": "swayFaction", "faction": "{{faction}}", "weight": {{weight}} }""");

    /// <summary>
    /// A character in <paramref name="Faction"/>, travelling alone from <paramref name="At"/> as the company
    /// "<paramref name="Id"/>-alone", with the persuasion <paramref name="Persuasion"/>, who strives to sway
    /// <paramref name="Sways"/> unless it is null, and for <paramref name="Goals"/> besides (goals as a scenario writes them).
    /// </summary>
    internal sealed record Member(string Id, string Faction, string At, int Persuasion = 5, string? Sways = null, string? Goals = null)
    {
        public string CharacterJson =>
            $$"""{ "id": "{{Id}}", "name": "The {{Id}}", "ratings": { "persuasion": {{Persuasion}} }, "goals": [{{string.Join(", ", new[] { Sways is null ? null : SwayGoal(Sways), Goals }.OfType<string>())}}] }""";

        public string CompanyJson => $$"""{ "id": "{{Id}}-alone", "name": "The {{Id}}'s company", "members": ["{{Id}}"], "at": "{{At}}" }""";
    }
}
