using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Scenarios;

namespace LotrTactics.Tests.Armies;

/// <summary>
/// Builds <see cref="ArmyScenario"/>s with characters, who can lead armies (spec "World model additions"). Each
/// character (<see cref="Person"/>) is in one of the army scenario's factions and travels in a company with the others
/// who name the same company. The scenario has the template for an army losing its leader, and those for a character
/// giving up, which anchors can bring about.
/// </summary>
internal static class LeaderScenario
{
    /// <summary>
    /// An <see cref="ArmyScenario.Json"/> scenario fielding <paramref name="armies"/> (see <see cref="Led"/>), with
    /// <paramref name="people"/> in its factions and companies.
    /// </summary>
    public static string JsonWithPeople(string[] armies, Person[] people, string? battles = null, string ends = "", string[]? places = null)
    {
        string json = ArmyScenario.Json(armies: armies, places: places, ends: ends, battles: battles);
        foreach (var (faction, name) in new[] { ("west", "The West"), ("east", "The East"), ("hillfolk", "The Hillfolk") })
        {
            string members = string.Join(", ", people.Where(p => p.Faction == faction).Select(p => $"\"{p.Id}\""));
            json = Replace(json, $"\"name\": \"{name}\", \"members\": []", $"\"name\": \"{name}\", \"members\": [{members}]");
        }

        string characters = string.Join(",\n", people.Select(p => p.Json));
        string companies = string.Join(
            ",\n",
            people.GroupBy(p => p.CompanyId).Select(g =>
                $$"""{ "id": "{{g.Key}}", "name": "The {{g.Key}}", "members": [{{string.Join(", ", g.Select(p => $"\"{p.Id}\""))}}], "at": "{{g.First().At}}" }"""));
        json = Replace(json, "\"factions\": [", $"\"characters\": [ {characters} ],\n  \"companies\": [ {companies} ],\n  \"factions\": [");
        return Replace(
            json,
            "\"start\": \"{date}: the run starts.\",",
            """
            "start": "{date}: the run starts.",
                "armyLeaderless": "{date}: {army} lose {character} and fight on without a leader.",
                "gaveUp": "{date}: {character} gives up.",
                "corrupted": "{date}: the will of {character} fails.",
                "effectSkipped": "{date}: {anchor} passes {subject} by.",
            """);
    }

    /// <summary><paramref name="army"/>, an <see cref="ArmyScenario.Army"/>, led by <paramref name="leader"/>.</summary>
    public static string Led(string army, string leader) => Replace(army, "\"name\":", $"\"leader\": \"{leader}\", \"name\":");

    /// <summary><paramref name="json"/> with the template for an army an anchor adds, which such an anchor needs.</summary>
    public static string WithArmyAppears(string json) =>
        Replace(json, "\"start\": \"{date}: the run starts.\",", "\"start\": \"{date}: the run starts.\",\n    \"armyAppears\": \"{date}: {army} appear at {place}.\",");

    /// <summary>Loads <paramref name="json"/> with <paramref name="anchors"/> beside <see cref="TestScenario.TravelMap"/>.</summary>
    public static Scenario Load(string json, params string[] anchors) => ArmyScenario.Load(TestScenario.WithAnchors(json, anchors));

    private static string Replace(string json, string what, string with) =>
        json.Contains(what, StringComparison.Ordinal)
            ? json.Replace(what, with, StringComparison.Ordinal)
            : throw new InvalidOperationException($"The scenario has no '{what}' to replace.");

    /// <summary>
    /// A character in <paramref name="Faction"/>, named after their id ("king" is "The king"), travelling in the company
    /// <paramref name="Company"/> (their own id if null) at <paramref name="At"/>, with the given leadership, prowess and
    /// stealth and every other rating 5, except perception, which is their prowess. A <paramref name="Goes"/> of null gives them
    /// no goals; otherwise they strive to reach that place. With <paramref name="Hunts"/>, they hunt that character.
    /// </summary>
    public sealed record Person(
        string Id, string Faction, string At, int Leadership = 5, int Prowess = 5, string? Company = null, string? Goes = null, string? Hunts = null, int Stealth = 5)
    {
        public string CompanyId => Company ?? Id;

        public string Json =>
            $$"""
            {
              "id": "{{Id}}", "name": "The {{Id}}",
              "goals": [{{Goals}}],
              "ratings": { "leadership": {{Leadership}}, "prowess": {{Prowess}}, "perception": {{Prowess}}, "stealth": {{Stealth}} }
            }
            """;

        private string Goals =>
            string.Join(", ", new[]
            {
                Goes is null ? null : $$"""{ "kind": "reachPlace", "place": "{{Goes}}", "weight": 1 }""",
                Hunts is null ? null : $$"""{ "kind": "hunt", "character": "{{Hunts}}", "staleAfter": 2, "searchWidening": 1, "weight": 1 }""",
            }.OfType<string>());
    }
}
