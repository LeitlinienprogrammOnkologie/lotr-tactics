using LotrTactics.Core.Armies;
using LotrTactics.Core.Chronicles;
using LotrTactics.Core.Decisions;
using LotrTactics.Core.Maps;

namespace LotrTactics.Core.Scenarios;

/// <summary>
/// The armies a scenario fields (design §5, §9), optional:
/// <code>
/// "armies": [ {
///   "id": "...", "name": "...",
///   "faction": "faction-id",                 // the faction it fights for
///   "strength": 1000,                        // a whole number of troops, 0 or more
///   "morale": 80,                            // optional, 0-100, 100 if left out
///   "at": "place-id",                        // where it starts
///   "marchPace": 1,                          // optional, more than 0, 1 if left out: days per travel day of a route
///   "goals": [                               // optional
///     { "kind": "reachPlace", "place": "...", "weight": 1 },  // or "holdPlace", "capturePlace" or "protectPlace"
///   ],
///   "leader": "character-id"                 // optional: the army leader, on the army's side, whose company starts at "at"
/// } ]
/// </code>
/// Army ids are unique among armies and companies. A character leads at most one army, whether the scenario fields it or
/// an anchor adds it, and two armies' leaders never start in the same company. A scenario with armies needs their templates:
/// <code>
/// "templates": {
///   "armyDeparture": "{date}: {army} ... {from} ... {to}.",   // an army marching off along a route
///   "armyArrival": "{date}: {army} ... {place}.",             // an army arriving at a place
///   "armySightingAtPlace": "{date}: {searcher} ... {army} ... {strength} ... {place}.",        // a hostile army sighted at a place
///   "armySightingOnRoute": "{date}: {searcher} ... {army} ... {strength} ... {from} ... {to}." // a hostile army sighted on a route
/// }
/// </code>
/// </summary>
public static partial class ScenarioFile
{
    /// <param name="factions">The ids of every faction in the scenario.</param>
    /// <param name="characters">The ids of every character in the scenario.</param>
    /// <param name="companies">The ids of every company in the scenario, which no army may share.</param>
    private static List<Army> Armies(
        IReadOnlyList<ArmyData> data, IReadOnlyList<string> factions, List<string> characters, IEnumerable<string> companies, Map map)
    {
        var armies = new List<Army>();
        var seen = new HashSet<string>(companies, StringComparer.Ordinal);
        for (int i = 0; i < data.Count; i++)
        {
            string where = $"armies[{i}]";
            var army = data[i];
            if (UniqueIds.Problem(army.Id, where, seen.Add) is { } problem)
            {
                throw new FormatException(problem);
            }

            armies.Add(ArmyOf(army, where, factions, characters, map));
        }

        return armies;
    }

    /// <summary>The army <paramref name="data"/> defines, at <paramref name="where"/>, with every field but its id checked.</summary>
    /// <param name="factions">The ids of every faction in the scenario.</param>
    /// <param name="characters">The ids of every character in the scenario.</param>
    private static Army ArmyOf(ArmyData data, string where, IReadOnlyList<string> factions, List<string> characters, Map map) =>
        new(
            data.Id,
            data.Name,
            FactionIn(factions, data.Faction, $"{where}.faction"),
            data.Strength >= 0 ? data.Strength : throw new FormatException($"{where}.strength must be 0 or more, but is {data.Strength}."),
            Morale(data.Morale, $"{where}.morale"),
            new AtPlace(PlaceOn(map, data.At, $"{where}.at")),
            [.. (data.Goals ?? []).Select((goal, g) => ToArmyGoal(goal, $"{where}.goals[{g}]", data.Id, characters, map))])
        {
            MarchPace = data.MarchPace switch
            {
                null => 1,
                > 0 => data.MarchPace.Value,
                _ => throw new FormatException($"{where}.marchPace must be more than 0, but is {data.MarchPace}."),
            },
            Leader = data.Leader is not { } leader || characters.Contains(leader, StringComparer.Ordinal)
                ? data.Leader
                : throw new FormatException($"{where}.leader names '{leader}', who is not one of the scenario's characters."),
        };

    private static double Morale(double? morale, string where) =>
        morale switch
        {
            null => Army.HighestMorale,
            >= Army.LowestMorale and <= Army.HighestMorale => morale.Value,
            _ => throw new FormatException($"{where} must be from {Army.LowestMorale} to {Army.HighestMorale}, but is {morale}."),
        };

    /// <summary>A goal an army can strive for: to reach, hold, capture or protect a place.</summary>
    private static Goal ToArmyGoal(GoalData data, string where, string army, List<string> characters, Map map) =>
        ToGoal(data, where, army, characters, map) is PlaceGoal goal
            ? goal
            : throw new FormatException($"{where} has a kind an army cannot strive for yet.");

    private static ScenarioTemplates WithArmyTemplates(ScenarioTemplates templates, TemplatesData data, bool hasArmies) =>
        templates with
        {
            ArmyDeparture = ArmyTemplate(
                "armyDeparture", data.ArmyDeparture, hasArmies, ChronicleSlots.Date, ChronicleSlots.Army, ChronicleSlots.From, ChronicleSlots.To),
            ArmyArrival = ArmyTemplate("armyArrival", data.ArmyArrival, hasArmies, ChronicleSlots.Date, ChronicleSlots.Army, ChronicleSlots.Place),
            ArmySightingAtPlace = ArmyTemplate(
                "armySightingAtPlace", data.ArmySightingAtPlace, hasArmies,
                ChronicleSlots.Date, ChronicleSlots.Searcher, ChronicleSlots.Army, ChronicleSlots.Strength, ChronicleSlots.Place),
            ArmySightingOnRoute = ArmyTemplate(
                "armySightingOnRoute", data.ArmySightingOnRoute, hasArmies,
                ChronicleSlots.Date, ChronicleSlots.Searcher, ChronicleSlots.Army, ChronicleSlots.Strength, ChronicleSlots.From, ChronicleSlots.To),
        };

    /// <summary>The template <paramref name="key"/>, which a scenario with armies needs.</summary>
    private static ChronicleTemplate? ArmyTemplate(string key, string? text, bool hasArmies, params string[] slots) =>
        text is not null ? At($"templates.{key}", () => ChronicleTemplate.Parse(text, slots).As(key))
        : hasArmies ? throw new FormatException($"templates.{key} is needed, because the scenario has armies.")
        : null;

    private sealed record ArmyData(
        string Id,
        string Name,
        string Faction,
        int Strength,
        string At,
        double? Morale = null,
        decimal? MarchPace = null,
        IReadOnlyList<GoalData>? Goals = null,
        string? Leader = null);
}
