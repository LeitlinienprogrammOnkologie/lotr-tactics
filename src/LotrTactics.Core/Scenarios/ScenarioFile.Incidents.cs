using System.Text.Json;
using System.Text.Json.Serialization;
using LotrTactics.Core.Chronicles;
using LotrTactics.Core.Incidents;
using LotrTactics.Core.Maps;

namespace LotrTactics.Core.Scenarios;

/// <summary>
/// The scenario's incidents (design §4.1). Its section names the incidents file and sets how often incidents happen:
/// <code>
/// "incidents": {
///   "file": "../incidents/....json",   // relative to the scenario file, read after the map
///   "dailyChance": 0.15                // the chance, from 0 to 1, that a company meets an incident on a given day
/// }
/// </code>
/// The incidents file sits beside the map, so every scenario on that map shares it, and the map stays as its import
/// writes it (design §13). Its shape:
/// <code>
/// {
///   "places": {                        // optional: the place incidents, keyed by the id of a place on the map
///     "place-id": [ {
///       "id": "...",                   // unique in the file
///       "name": "...",
///       "weight": 1,                   // optional, 1 by default; more than 0
///       "subject": "army",             // optional: "company" or "army" if only one of them can meet it
///       "effects": [ ... ],            // see ScenarioFile.IncidentEffects.cs
///       "template": "{date}: {subject} ... {place}."   // and {character} where an effect picks one member
///     } ]
///   }
/// }
/// </code>
/// A scenario without "incidents" has none (<see cref="IncidentRules.None"/>), and plays as it would without them.
/// </summary>
public static partial class ScenarioFile
{
    private static readonly IncidentsJson IncidentsContext = new(DataFile.NewOptions());

    /// <summary>
    /// Reads the incidents file the section <paramref name="section"/> of the scenario file <paramref name="name"/> names,
    /// through <paramref name="read"/>, or gives no incidents if there is no section.
    /// </summary>
    /// <exception cref="ScenarioException">The file is missing, or does not describe valid incidents on <paramref name="map"/>.</exception>
    private static IReadOnlyList<Incident> ReadIncidents(string name, IncidentsSectionData? section, Func<string, string?> read, Map map)
    {
        if (section is null)
        {
            return [];
        }

        string path = Resolve(name, section.File);
        var data = DataFile.Parse(path, DataFile.Text(read, path, "incidents"), "incidents", IncidentsContext.IncidentsData);
        try
        {
            return PlaceIncidents(data, map);
        }
        catch (FormatException e)
        {
            throw new ScenarioException($"The incidents file '{path}' is not valid: {e.Message}", e);
        }
    }

    private static IncidentRules IncidentRulesOf(IncidentsSectionData? section, IReadOnlyList<Incident> incidents) =>
        section is null ? IncidentRules.None
        : section.DailyChance is >= 0 and <= 1 ? new IncidentRules(section.DailyChance, incidents)
        : throw new FormatException($"incidents.dailyChance must be from 0 to 1, but is {section.DailyChance}.");

    /// <summary>The place incidents of <paramref name="data"/>, in the map's place order and each place's in file order.</summary>
    private static List<Incident> PlaceIncidents(IncidentsData data, Map map)
    {
        var places = data.Places ?? new Dictionary<string, IReadOnlyList<IncidentData>>(StringComparer.Ordinal);
        foreach (string place in places.Keys.Order(StringComparer.Ordinal))
        {
            _ = PlaceOn(map, place, "places");
        }

        var ids = new HashSet<string>(StringComparer.Ordinal);
        var incidents = new List<Incident>();
        foreach (var place in map.Places.Where(p => places.ContainsKey(p.Id)))
        {
            var list = places[place.Id];
            for (int i = 0; i < list.Count; i++)
            {
                string where = $"places.{place.Id}[{i}]";
                if (UniqueIds.Problem(list[i].Id, where, ids.Add) is { } problem)
                {
                    throw new FormatException(problem);
                }

                incidents.Add(PlaceIncident(list[i], where, place.Id));
            }
        }

        return incidents;
    }

    private static Incident PlaceIncident(IncidentData data, string where, string place)
    {
        if (!double.IsFinite(data.Weight) || data.Weight <= 0)
        {
            throw new FormatException($"{where}.weight must be more than 0, but is {data.Weight}.");
        }

        var effects = data.Effects.Select((effect, e) => IncidentEffectOf(effect, $"{where}.effects[{e}]")).ToList();
        List<string> slots = [ChronicleSlots.Date, ChronicleSlots.Subject, ChronicleSlots.Place];
        if (effects.Exists(e => e.PicksAMember))
        {
            slots.Add(ChronicleSlots.Character);
        }

        return new Incident(
            data.Id,
            data.Name,
            place,
            data.Weight,
            [new StandsAt(place), .. SubjectFilter(data.Subject, effects, where)],
            effects,
            At($"{where}.template", () => ChronicleTemplate.Parse(data.Template, [.. slots]).As(IncidentKind)));
    }

    /// <summary>
    /// The filter for who can meet an incident whose <c>subject</c> is <paramref name="subject"/>: a company, an army, or
    /// either if it has none. An effect that acts only on an army needs an incident only an army can meet, and one that
    /// acts only on a company needs an incident a company can meet.
    /// </summary>
    private static List<IncidentFilter> SubjectFilter(string? subject, List<IncidentEffect> effects, string where)
    {
        SubjectKind? kind = subject switch
        {
            null => null,
            "company" => SubjectKind.Company,
            "army" => SubjectKind.Army,
            _ => throw new FormatException($"{where}.subject must be \"company\" or \"army\", but is '{subject}'."),
        };

        for (int e = 0; e < effects.Count; e++)
        {
            string written = subject is null ? "is left out" : $"is '{subject}'";
            switch (effects[e].ActsOnlyOn)
            {
                case SubjectKind.Army when kind != SubjectKind.Army:
                    throw new FormatException($"{where}.subject must be \"army\" for its effects[{e}], which acts only on an army, but {written}.");
                case SubjectKind.Company when kind == SubjectKind.Army:
                    throw new FormatException($"{where}.subject must be \"company\" for its effects[{e}], which acts only on a company, but {written}.");
            }
        }

        return kind is { } only ? [new MetBy(only)] : [];
    }

    /// <summary>The kind of every incident's chronicle entry.</summary>
    private const string IncidentKind = "incident";

    private sealed record IncidentsSectionData(string File, double DailyChance);

    private sealed record IncidentsData(IReadOnlyDictionary<string, IReadOnlyList<IncidentData>>? Places = null);

    /// <param name="Effects">Each effect as written, read by its kind (<see cref="IncidentEffectOf"/>).</param>
    /// <param name="Subject">Who can meet it: "company", "army", or either if it is left out.</param>
    private sealed record IncidentData(string Id, string Name, IReadOnlyList<JsonElement> Effects, string Template, double Weight = 1, string? Subject = null);

    /// <summary>
    /// The source-generated metadata for reading an incidents file, used with <see cref="DataFile.NewOptions"/>: the file
    /// itself, and each incident effect, which is read on its own once its kind is known to be one an incident may have.
    /// </summary>
    [JsonSerializable(typeof(IncidentsData))]
    [JsonSerializable(typeof(IncidentEffectData))]
    private sealed partial class IncidentsJson : JsonSerializerContext;
}
