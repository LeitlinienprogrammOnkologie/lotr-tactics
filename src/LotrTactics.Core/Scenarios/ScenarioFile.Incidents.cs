using System.Text.Json;
using System.Text.Json.Serialization;
using LotrTactics.Core.Chronicles;
using LotrTactics.Core.Factions;
using LotrTactics.Core.Incidents;
using LotrTactics.Core.Maps;

namespace LotrTactics.Core.Scenarios;

/// <summary>
/// The scenario's incidents (design §4.1). Its section names the incidents file and sets how often incidents happen:
/// <code>
/// "incidents": {
///   "file": "../incidents/....json",   // relative to the scenario file, read after the map
///   "dailyChance": 0.15,               // the chance, from 0 to 1, that a company meets an incident on a given day
///   "cooldown": 5                      // optional, 0 by default: the days after a common incident happens that nobody
///                                      // meets it again; nobody else meets it on the day it happens either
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
///       "side": "side-id",             // optional: a side's id, or "either" (by default); a company is on the side
///                                      // of each of its members who act
///       "subject": "army",             // optional: "company", "army" or "either" (by default)
///       "effects": [ ... ],            // see ScenarioFile.IncidentEffects.cs
///       "template": "{date}: {subject} ... {place}."   // and {character} where an effect picks one member
///     } ]
///   },
///   "common": [ {                      // optional: incidents that can happen anywhere, after the place incidents
///     "id": "...",                     // unique in the file, among the place incidents too
///     "name": "...", "weight": 1, "side": "...", "effects": [ ... ],   // as for a place incident
///     "where": "route",                // optional: "place", "route" or "either" (by default)
///     "terrain": [ "forest" ],         // optional: on a route, only these terrains, each that of a route on the map
///     "template": "{date}: {subject} ..."  // {place} only where "place", {from} and {to} only where "route"
///   } ]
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
    /// <param name="sides">The scenario's sides, which an incident's side filter names.</param>
    private static IReadOnlyList<Incident> ReadIncidents(string name, IncidentsSectionData? section, Func<string, string?> read, Map map, Sides sides)
    {
        if (section is null)
        {
            return [];
        }

        string path = Resolve(name, section.File);
        var data = DataFile.Parse(path, DataFile.Text(read, path, "incidents"), "incidents", IncidentsContext.IncidentsData);
        try
        {
            var ids = new HashSet<string>(StringComparer.Ordinal);
            return [.. PlaceIncidents(data, map, ids, sides), .. CommonIncidents(data, map, ids, sides)];
        }
        catch (FormatException e)
        {
            throw new ScenarioException($"The incidents file '{path}' is not valid: {e.Message}", e);
        }
    }

    private static IncidentRules IncidentRulesOf(IncidentsSectionData? section, IReadOnlyList<Incident> incidents) =>
        section is null ? IncidentRules.None
        : section.DailyChance is not (>= 0 and <= 1) ? throw new FormatException($"incidents.dailyChance must be from 0 to 1, but is {section.DailyChance}.")
        : section.Cooldown < 0 ? throw new FormatException($"incidents.cooldown must be 0 or more, but is {section.Cooldown}.")
        : new IncidentRules(section.DailyChance, incidents) { Cooldown = section.Cooldown };

    /// <summary>The place incidents of <paramref name="data"/>, in the map's place order and each place's in file order.</summary>
    private static List<Incident> PlaceIncidents(IncidentsData data, Map map, HashSet<string> ids, Sides sides)
    {
        var places = data.Places ?? new Dictionary<string, IReadOnlyList<IncidentData>>(StringComparer.Ordinal);
        foreach (string place in places.Keys.Order(StringComparer.Ordinal))
        {
            _ = PlaceOn(map, place, "places");
        }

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

                incidents.Add(PlaceIncident(list[i], where, place.Id, sides));
            }
        }

        return incidents;
    }

    private static Incident PlaceIncident(IncidentData data, string where, string place, Sides sides)
    {
        if (data.Where is not null || data.Terrain is not null)
        {
            throw new FormatException($"{where} has \"where\" or \"terrain\", which only a common incident may have: a place incident happens at its place.");
        }

        return IncidentOf(data, where, place, [new ComesTo(place)], [ChronicleSlots.Place], sides);
    }

    /// <summary>The common incidents of <paramref name="data"/>, in file order.</summary>
    private static List<Incident> CommonIncidents(IncidentsData data, Map map, HashSet<string> ids, Sides sides)
    {
        var incidents = new List<Incident>();
        var common = data.Common ?? [];
        for (int i = 0; i < common.Count; i++)
        {
            string where = $"common[{i}]";
            if (UniqueIds.Problem(common[i].Id, where, ids.Add) is { } problem)
            {
                throw new FormatException(problem);
            }

            incidents.Add(CommonIncident(common[i], where, map, sides));
        }

        return incidents;
    }

    /// <summary>
    /// A common incident: one that can happen at any place, on any route or both (its "where"), and on a route only on
    /// the terrains it lists, if it lists any. Its template can name where the subject stands only if "where" says.
    /// </summary>
    private static Incident CommonIncident(IncidentData data, string where, Map map, Sides sides)
    {
        List<IncidentFilter> filters = [];
        List<string> slots = [];
        switch (data.Where)
        {
            case "place":
                filters.Add(new AtAPlace());
                slots.Add(ChronicleSlots.Place);
                break;
            case "route":
                filters.Add(new OnARoute());
                slots.AddRange([ChronicleSlots.From, ChronicleSlots.To]);
                break;
            case null or "either":
                break;
            default:
                throw new FormatException($"{where}.where must be \"place\", \"route\" or \"either\", but is '{data.Where}'.");
        }

        if (data.Terrain is { } terrains)
        {
            filters.Add(new OnTerrain(TerrainsOn(map, terrains, $"{where}.terrain")));
        }

        return IncidentOf(data, where, place: null, filters, slots, sides);
    }

    /// <summary>The filter that keeps an incident to the subjects of one side, if <paramref name="side"/> names one.</summary>
    private static List<IncidentFilter> SideFilter(string? side, string where, Sides sides) =>
        side switch
        {
            null or "either" => [],
            _ => sides.Declared.FirstOrDefault(s => string.Equals(s.Id, side, StringComparison.Ordinal)) is { } named
                ? [new OnSide(named)]
                : throw new FormatException($"{where} names '{side}', which is not one of the scenario's sides ({IdsOf(sides.Declared)}) or \"either\"."),
        };

    /// <summary><paramref name="terrains"/>, each the terrain of some route on <paramref name="map"/>.</summary>
    private static List<string> TerrainsOn(Map map, IReadOnlyList<string> terrains, string where)
    {
        if (terrains.Count == 0)
        {
            throw new FormatException($"{where} must list at least one terrain.");
        }

        for (int t = 0; t < terrains.Count; t++)
        {
            if (!map.Routes.Any(r => string.Equals(r.Terrain, terrains[t], StringComparison.Ordinal)))
            {
                throw new FormatException($"{where}[{t}] names '{terrains[t]}', which is not the terrain of any route on the map '{map.Name}'.");
            }
        }

        return [.. terrains];
    }

    /// <summary>
    /// The incident <paramref name="data"/> at <paramref name="where"/>, with <paramref name="filters"/>, and a template
    /// that may use <paramref name="whereSlots"/> besides the date, the subject and the member an effect picks.
    /// </summary>
    private static Incident IncidentOf(IncidentData data, string where, string? place, List<IncidentFilter> filters, List<string> whereSlots, Sides sides)
    {
        if (!double.IsFinite(data.Weight) || data.Weight <= 0)
        {
            throw new FormatException($"{where}.weight must be more than 0, but is {data.Weight}.");
        }

        var effects = data.Effects.Select((effect, e) => IncidentEffectOf(effect, $"{where}.effects[{e}]")).ToList();
        List<string> slots = [ChronicleSlots.Date, ChronicleSlots.Subject, .. whereSlots];
        if (effects.Exists(e => e.PicksAMember))
        {
            slots.Add(ChronicleSlots.Character);
        }

        return new Incident(
            data.Id,
            data.Name,
            place,
            data.Weight,
            [.. filters, .. SideFilter(data.Side, $"{where}.side", sides), .. SubjectFilter(data.Subject, effects, where)],
            effects,
            At($"{where}.template", () => ChronicleTemplate.Parse(data.Template, [.. slots]).As(IncidentKind)));
    }

    /// <summary>
    /// The filter for who can meet an incident whose <c>subject</c> is <paramref name="subject"/>: a company, an army, or
    /// either if it has none or says "either". An effect that acts only on an army needs an incident only an army can
    /// meet, and one that acts only on a company needs an incident a company can meet.
    /// </summary>
    private static List<IncidentFilter> SubjectFilter(string? subject, List<IncidentEffect> effects, string where)
    {
        SubjectKind? kind = subject switch
        {
            null or "either" => null,
            "company" => SubjectKind.Company,
            "army" => SubjectKind.Army,
            _ => throw new FormatException($"{where}.subject must be \"company\", \"army\" or \"either\", but is '{subject}'."),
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

    private sealed record IncidentsSectionData(string File, double DailyChance, int Cooldown = 0);

    private sealed record IncidentsData(
        IReadOnlyDictionary<string, IReadOnlyList<IncidentData>>? Places = null,
        IReadOnlyList<IncidentData>? Common = null);

    /// <param name="Effects">Each effect as written, read by its kind (<see cref="IncidentEffectOf"/>).</param>
    /// <param name="Side">The id of the side whose subjects alone can meet the incident, or "either" (by default).</param>
    /// <param name="Where">A common incident's "place", "route" or "either" (by default).</param>
    /// <param name="Terrain">The route terrains a common incident is limited to, or null for any.</param>
    /// <param name="Subject">Who can meet it: "company", "army" or "either" (by default).</param>
    private sealed record IncidentData(
        string Id,
        string Name,
        IReadOnlyList<JsonElement> Effects,
        string Template,
        double Weight = 1,
        string? Side = null,
        string? Where = null,
        IReadOnlyList<string>? Terrain = null,
        string? Subject = null);

    /// <summary>
    /// The source-generated metadata for reading an incidents file, used with <see cref="DataFile.NewOptions"/>: the file
    /// itself, and each incident effect, which is read on its own once its kind is known to be one an incident may have.
    /// </summary>
    [JsonSerializable(typeof(IncidentsData))]
    [JsonSerializable(typeof(IncidentEffectData))]
    private sealed partial class IncidentsJson : JsonSerializerContext;
}
