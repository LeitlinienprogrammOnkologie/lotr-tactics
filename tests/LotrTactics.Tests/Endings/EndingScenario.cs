using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Encounters;
using LotrTactics.Tests.Scenarios;

namespace LotrTactics.Tests.Endings;

/// <summary>
/// A scenario for the ending rule (design §10) on <see cref="TestScenario.TravelMap"/>, with one character on each
/// side. The walker, of the travellers (good unless the test says otherwise), travels as the company "walkers"; the
/// rider, of the hunters (evil unless the test says otherwise), rides alone as the company "riders". If the test asks
/// for one, the bystander, a neutral character in no faction, travels with the walker. Everyone starts at Ashford unless
/// the test says otherwise, and a goal place of null means no goal, so that company stays where it is. Ratings the test
/// leaves out are 5. The run's only end condition is a "deadline" far beyond any last stand or stall unless the test
/// sets it, so only the ending rule ends it. The walker and the rider hunt each other, as in an
/// <see cref="EncounterScenario"/>, so either falls upon the other when they spot them (design §9).
/// </summary>
internal static class EndingScenario
{
    /// <summary>
    /// The ending rule's templates: "goodWins" and "evilWins" stand for each side's own <c>wins</c> template
    /// (<see cref="TestScenario.SidesJson"/>), and "draw" and "undecided" are the rule's.
    /// </summary>
    public static readonly IReadOnlyList<string> EveryEnding = ["goodWins", "evilWins", "draw", "undecided"];

    private static readonly Dictionary<string, string> EndingTemplates = new(StringComparer.Ordinal)
    {
        ["goodWins"] = "{date}: the good side wins.",
        ["evilWins"] = "{date}: the evil side wins.",
        ["draw"] = "{date}: neither side has anyone left, and the run is a draw.",
        ["undecided"] = "{date}: nothing has changed for too long, and the run ends undecided.",
    };

    /// <param name="lengths">
    /// Properties that go first in <c>"endingRule"</c>, each followed by a comma, such as <c>"lastStandDays": 3,</c>.
    /// </param>
    /// <param name="endings">The keys of the ending rule's templates the scenario gives: all of them unless the test says.</param>
    public static string Json(
        Stats? walker = null,
        string? walkerGoes = null,
        string walkersAt = "ashford",
        Stats? rider = null,
        string? riderGoes = null,
        string ridersAt = "ashford",
        Stats? bystander = null,
        int travellersDisposition = 100,
        int huntersDisposition = -100,
        string lengths = "",
        string deadline = "1 January 3021",
        IReadOnlyList<string>? endings = null) =>
        $$"""
        {
          "name": "Ending test",
          "calendar": "{{TestScenario.ShireCalendar}}",
          "map": "map.json",
          "start": "23 September 3018",
          {{TestScenario.SidesJson(goodWins: (endings ?? EveryEnding).Contains("goodWins"), evilWins: (endings ?? EveryEnding).Contains("evilWins"))}}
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
            { "id": "travellers", "name": "The travellers", "disposition": {{travellersDisposition}}, "members": ["walker"] },
            { "id": "hunters", "name": "The hunters", "disposition": {{huntersDisposition}}, "members": ["rider"] }
          ],
          "characters": [
            { "id": "walker", "name": "The walker", "goals": [{{EncounterScenario.Goals(walkerGoes, walkersAt, EncounterScenario.TheRider)}}], "ratings": {{(walker ?? new Stats()).Json}} },
            { "id": "rider", "name": "The rider", "goals": [{{EncounterScenario.Goals(riderGoes, ridersAt, EncounterScenario.TheWalker)}}], "ratings": {{(rider ?? new Stats()).Json}} }
            {{(bystander is null ? "" : $$""", { "id": "bystander", "name": "The bystander", "ratings": {{bystander.Json}} }""")}}
          ],
          "companies": [
            { "id": "walkers", "name": "The walkers", "members": ["walker"{{(bystander is null ? "" : ", \"bystander\"")}}], "at": "{{walkersAt}}" },
            { "id": "riders", "name": "The riders", "members": ["rider"], "at": "{{ridersAt}}" }
          ],
          "endingRule": {
            {{lengths}}
            "templates": { {{string.Join(", ", (endings ?? EveryEnding).Where(e => e is "draw" or "undecided").Select(e => $"\"{e}\": \"{EndingTemplates[e]}\""))}} }
          },
          "endConditions": [
            { "kind": "date", "id": "deadline", "date": "{{deadline}}", "template": "{date}: the deadline passes." }
          ]
        }
        """;

    public static Scenario Load(string json) => TestScenario.Load(json, TestScenario.TravelMap);
}
