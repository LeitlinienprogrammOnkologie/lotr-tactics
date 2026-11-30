using System.Text.Json.Serialization;
using LotrTactics.Core.Calendars;
using LotrTactics.Core.Characters;
using LotrTactics.Core.Chronicles;
using LotrTactics.Core.Decisions;
using LotrTactics.Core.Maps;

namespace LotrTactics.Core.Scenarios;

/// <summary>
/// Loads a scenario file. Its shape so far:
/// <code>
/// {
///   "name": "...",
///   "calendar": "../calendars/shire-reckoning.json",   // relative to the scenario file
///   "map": "../maps/....json",                          // optional, relative to the scenario file
///   "start": "23 September 3018",                       // a date on that calendar
///   "templates": {
///     "start": "{date}: ...",
///     "departure": "{date}: {company} ... {from} ... {to}.",  // required when there are companies
///     "arrival": "{date}: {company} ... {place}."             // required when there are companies
///   },
///   "characters": [ { "id": "...", "name": "...", "goals": [ { "kind": "reachPlace", "place": "...", "weight": 1 } ] } ],
///   "companies": [ { "id": "...", "name": "...", "members": [ "character-id", ... ], "at": "place-id" } ],
///   "endConditions": [
///     { "kind": "date", "id": "...", "date": "30 October 3018", "template": "{date}: ..." },
///     { "kind": "reaches", "id": "...", "character": "...", "place": "...", "template": "{date}: {character} ... {place}." }
///   ],
///   "anchors": [ ... ],                                 // optional, see ScenarioFile.Anchors.cs
///   "fate": { "budget": 12, "costPer10Points": 1 }      // optional, see ScenarioFile.Fate.cs
/// }
/// </code>
/// Every character must be in exactly one company.
/// </summary>
public static partial class ScenarioFile
{
    /// <exception cref="ScenarioException">The file, or a file it references, is missing or invalid.</exception>
    public static Scenario Load(string path)
    {
        ArgumentNullException.ThrowIfNull(path);

        var data = DataFile.Read<ScenarioData>(path, "scenario");
        var calendar = CalendarFile.Load(DataFile.Resolve(path, data.Calendar));
        var map = data.Map is { } mapPath ? MapFile.Load(DataFile.Resolve(path, mapPath)) : Map.Empty;
        try
        {
            var characters = Characters(data.Characters ?? [], map);
            var companies = Companies(data.Companies ?? [], characters, map);
            return new Scenario(
                data.Name,
                calendar,
                At("start", () => calendar.Parse(data.Start)),
                Templates(data.Templates, companies.Count > 0),
                EndConditions(data.EndConditions, calendar, characters, map),
                map,
                characters,
                companies)
            {
                Anchors = Anchors(data.Anchors ?? [], calendar, characters, map),
                Fate = Fate(data.Fate),
            };
        }
        catch (FormatException e)
        {
            throw new ScenarioException($"The scenario file '{path}' is not valid: {e.Message}", e);
        }
    }

    private static ScenarioTemplates Templates(TemplatesData data, bool hasCompanies)
    {
        return new ScenarioTemplates(
            At("templates.start", () => ChronicleTemplate.Parse(data.Start, ChronicleSlots.Date)),
            Optional("departure", data.Departure, ChronicleSlots.Date, ChronicleSlots.Company, ChronicleSlots.From, ChronicleSlots.To),
            Optional("arrival", data.Arrival, ChronicleSlots.Date, ChronicleSlots.Company, ChronicleSlots.Place));

        ChronicleTemplate? Optional(string key, string? text, params string[] slots) =>
            text is not null ? At($"templates.{key}", () => ChronicleTemplate.Parse(text, slots))
            : hasCompanies ? throw new FormatException($"templates.{key} is needed, because the scenario has companies.")
            : null;
    }

    private static List<Character> Characters(IReadOnlyList<CharacterData> data, Map map)
    {
        var characters = new List<Character>();
        for (int i = 0; i < data.Count; i++)
        {
            string where = $"characters[{i}]";
            var character = data[i];
            if (string.IsNullOrWhiteSpace(character.Id) || characters.Exists(c => string.Equals(c.Id, character.Id, StringComparison.Ordinal)))
            {
                throw new FormatException($"{where}.id must be present and unique, but is '{character.Id}'.");
            }

            var goals = (character.Goals ?? []).Select((goal, g) => ToGoal(goal, $"{where}.goals[{g}]", map)).ToList();
            characters.Add(new Character(character.Id, character.Name, goals));
        }

        return characters;
    }

    private static Goal ToGoal(GoalData data, string where, Map map)
    {
        if (!(data.Weight > 0))
        {
            throw new FormatException($"{where}.weight must be more than 0, but is {data.Weight}.");
        }

        return data switch
        {
            ReachPlaceGoalData reach => new ReachPlaceGoal(PlaceOn(map, reach.Place, $"{where}.place"), reach.Weight),
            _ => throw new FormatException($"{where} has a kind this version cannot read."),
        };
    }

    private static List<Company> Companies(IReadOnlyList<CompanyData> data, List<Character> characters, Map map)
    {
        var companies = new List<Company>();
        var companyOf = new Dictionary<string, string>(StringComparer.Ordinal);
        for (int i = 0; i < data.Count; i++)
        {
            string where = $"companies[{i}]";
            var company = data[i];
            if (string.IsNullOrWhiteSpace(company.Id) || companies.Exists(c => string.Equals(c.Id, company.Id, StringComparison.Ordinal)))
            {
                throw new FormatException($"{where}.id must be present and unique, but is '{company.Id}'.");
            }

            if (company.Members.Count == 0)
            {
                throw new FormatException($"{where}.members must name at least one character.");
            }

            foreach (string member in company.Members)
            {
                if (!characters.Exists(c => string.Equals(c.Id, member, StringComparison.Ordinal)))
                {
                    throw new FormatException($"{where}.members names '{member}', who is not one of the scenario's characters.");
                }

                if (!companyOf.TryAdd(member, company.Id))
                {
                    throw new FormatException($"{where}.members names '{member}', who is already in the company '{companyOf[member]}'.");
                }
            }

            var at = new AtPlace(PlaceOn(map, company.At, $"{where}.at"));
            companies.Add(new Company(company.Id, company.Name, company.Members, at));
        }

        foreach (var character in characters)
        {
            if (!companyOf.ContainsKey(character.Id))
            {
                throw new FormatException($"The character '{character.Id}' is in no company. A character travelling alone is a company of one.");
            }
        }

        return companies;
    }

    private static List<EndCondition> EndConditions(IReadOnlyList<EndConditionData> data, Calendar calendar, List<Character> characters, Map map)
    {
        if (data.Count == 0)
        {
            throw new FormatException("endConditions must list at least one end condition, or the run would never end.");
        }

        var conditions = new List<EndCondition>();
        for (int i = 0; i < data.Count; i++)
        {
            string where = $"endConditions[{i}]";
            EndCondition condition = data[i] switch
            {
                DateEndConditionData date => new DateEndCondition(
                    date.Id,
                    At($"{where}.date", () => calendar.Parse(date.Date)),
                    At($"{where}.template", () => ChronicleTemplate.Parse(date.Template, ChronicleSlots.Date))),
                ReachesEndConditionData reaches => new ReachesEndCondition(
                    reaches.Id,
                    CharacterIn(characters, reaches.Character, $"{where}.character"),
                    PlaceOn(map, reaches.Place, $"{where}.place"),
                    At($"{where}.template", () => ChronicleTemplate.Parse(
                        reaches.Template, ChronicleSlots.Date, ChronicleSlots.Character, ChronicleSlots.Place))),
                _ => throw new FormatException($"{where} has a kind this version cannot read."),
            };

            if (string.IsNullOrWhiteSpace(condition.Id) || conditions.Exists(c => string.Equals(c.Id, condition.Id, StringComparison.Ordinal)))
            {
                throw new FormatException($"{where}.id must be present and unique, but is '{condition.Id}'.");
            }

            conditions.Add(condition);
        }

        return conditions;
    }

    private static string CharacterIn(List<Character> characters, string character, string where) =>
        characters.Exists(c => string.Equals(c.Id, character, StringComparison.Ordinal))
            ? character
            : throw new FormatException($"{where} names '{character}', who is not one of the scenario's characters.");

    private static string PlaceOn(Map map, string place, string where) =>
        map.HasPlace(place) ? place : throw new FormatException($"{where} names '{place}', which is not a place on the map '{map.Name}'.");

    /// <summary>Runs <paramref name="read"/>, prefixing any format error with where in the file it happened.</summary>
    private static T At<T>(string where, Func<T> read)
    {
        try
        {
            return read();
        }
        catch (FormatException e)
        {
            throw new FormatException($"{where}: {e.Message}", e);
        }
    }

    private sealed record ScenarioData(
        string Name,
        string Calendar,
        string Start,
        TemplatesData Templates,
        IReadOnlyList<EndConditionData> EndConditions,
        string? Map = null,
        IReadOnlyList<CharacterData>? Characters = null,
        IReadOnlyList<CompanyData>? Companies = null,
        IReadOnlyList<AnchorData>? Anchors = null,
        FateData? Fate = null);

    private sealed record TemplatesData(string Start, string? Departure = null, string? Arrival = null);

    private sealed record CharacterData(string Id, string Name, IReadOnlyList<GoalData>? Goals = null);

    [JsonPolymorphic(TypeDiscriminatorPropertyName = "kind")]
    [JsonDerivedType(typeof(ReachPlaceGoalData), "reachPlace")]
    private abstract record GoalData(double Weight);

    private sealed record ReachPlaceGoalData(string Place, double Weight) : GoalData(Weight);

    private sealed record CompanyData(string Id, string Name, IReadOnlyList<string> Members, string At);

    [JsonPolymorphic(TypeDiscriminatorPropertyName = "kind")]
    [JsonDerivedType(typeof(DateEndConditionData), "date")]
    [JsonDerivedType(typeof(ReachesEndConditionData), "reaches")]
    private abstract record EndConditionData(string Id, string Template);

    private sealed record DateEndConditionData(string Id, string Date, string Template) : EndConditionData(Id, Template);

    private sealed record ReachesEndConditionData(string Id, string Character, string Place, string Template) : EndConditionData(Id, Template);
}
