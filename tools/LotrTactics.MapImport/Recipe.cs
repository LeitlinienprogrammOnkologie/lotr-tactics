using System.Text.Json;
using System.Text.Json.Serialization;

namespace LotrTactics.MapImport;

/// <summary>
/// An import recipe, such as tests/LotrTactics.Tests/Fixtures/road-to-rivendell/maps/road-to-rivendell.import.json: which layers to read, which places to take from them or add by hand,
/// and which routes join them. It holds names and choices only, never coordinates, so it can be committed.
/// <code>
/// {
///   "name": "...",
///   "layers": { "places": "../../../../../data/gis/me-gis/Combined_Placenames", "roads": "...", "rivers": "..." },
///   "map": "road-to-rivendell.json",
///   "positions": "../../../../../data/gis/positions/road-to-rivendell.json",
///   "maxSnapMetres": 6000,
///   "joinMetres": 500,
///   "calibration": {
///     "calendar": "../calendars/shire-reckoning.json",
///     "journeys": [
///       {
///         "travellers": "Who made the journey",
///         "source": "Where its dates come from, such as Appendix B, 23 to 29 September 3018",
///         "stops": [
///           { "place": "place-id", "date": "23 September 3018", "event": "What the books say happened, in our own words." },
///           { "place": "place-id" },
///           { "place": "place-id", "date": "26 September 3018", "event": "..." }
///         ]
///       }
///     ],
///     "uncalibrated": [
///       { "travellers": "...", "source": "...", "stops": [ ... ], "reason": "Why travel days are not calibrated against this journey." }
///     ]
///   },
///   "kmPerDay": { "moor": 10 },
///   "regions": [ { "id": "region-id", "name": "..." } ],
///   "places": [
///     { "id": "...", "name": "...", "gis": "Name in the place layer", "region": "region-id", "description": "What the place is, in our own words." },
///     { "id": "...", "name": "...", "gis": "...", "offRoad": true, "edge": true },
///     { "id": "...", "name": "...", "crossing": { "road": ["place-id", "place-id"], "river": "River name" } },
///     { "id": "...", "name": "...", "along": { "road": ["place-id", "place-id"], "fraction": 0.25 } },
///     { "id": "...", "name": "...", "along": { "crossCountry": ["place-id", "place-id"], "fraction": 0.7 } }
///   ],
///   "routes": [ { "between": ["place-id", "place-id"], "way": "road", "terrain": "road", "danger": 0 } ]
/// }
/// </code>
/// Paths are relative to the recipe. A layer is named without its extension; the tool reads its .shp and .dbf.
/// A place on the road is snapped to the nearest road if that is no farther than maxSnapMetres. Road lines whose end
/// stops within joinMetres of another road are joined to it. Regions and edge places are optional and go into the map
/// as they are: a recipe with regions must put every place in one, as the map must (<see cref="Core.Scenarios.MapFile"/>).
/// <para>
/// Travel days come from the calibration, journeys the books date, because the layers aren't drawn to Tolkien's
/// scale (design §5). Consecutive stops must be joined by a route. The travellers set out at the start of the first
/// stop's date and arrive at each later dated stop by the end of its date, so the days between two dated stops are
/// known, and are split over the routes between them in proportion to their lengths in the layers. Journeys are
/// calibrated in order: a route an earlier journey has calibrated keeps its days, and the rest of the leg's days are
/// split over its other routes. That sets a pace for each terrain the dated journeys cross: their kilometres on that
/// terrain over their days there. Every other route, including those after a journey's last date, goes at its
/// terrain's pace, and kmPerDay gives the pace of a terrain no dated journey crosses. Travel days are to the nearest
/// tenth of a day; a leg's days add up exactly. A dated journey that would mislead the calibration goes in
/// "uncalibrated" with its reason, and neither sets nor checks any route's days. Every journey, calibrated or not, names
/// the source of its dates, which the tool doesn't read.
/// </para>
/// </summary>
internal sealed record Recipe(
    string Name,
    RecipeLayers Layers,
    string Map,
    string Positions,
    double MaxSnapMetres,
    double JoinMetres,
    IReadOnlyList<RecipePlace> Places,
    IReadOnlyList<RecipeRoute> Routes,
    IReadOnlyDictionary<string, double>? KmPerDay = null,
    RecipeCalibration? Calibration = null,
    IReadOnlyList<RecipeRegion>? Regions = null)
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
    };

    /// <exception cref="MapImportException">The recipe is missing or not valid.</exception>
    public static Recipe Load(string path)
    {
        string json;
        try
        {
            json = File.ReadAllText(path);
        }
        catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException)
        {
            throw new MapImportException($"Could not find the import recipe '{path}'.", e);
        }

        try
        {
            return JsonSerializer.Deserialize<Recipe>(json, Options)
                ?? throw new MapImportException($"The import recipe '{path}' is empty.");
        }
        catch (JsonException e)
        {
            throw new MapImportException($"The import recipe '{path}' is not valid: {e.Message}", e);
        }
    }
}

/// <summary>The layers to read, each a path without its extension.</summary>
internal sealed record RecipeLayers(string Places, string Roads, string Rivers);

/// <summary>
/// A place on the imported map. It comes from the place layer (<see cref="Gis"/>, the layer's name for it), or is
/// added by hand where a road crosses a river (<see cref="Crossing"/>) or part of the way along a road or a straight
/// way across country (<see cref="Along"/>). A place from the layer is snapped to the nearest road unless it is
/// <see cref="OffRoad"/>. Its description, its region and whether it is an edge place go into the map as they are.
/// </summary>
internal sealed record RecipePlace(
    string Id,
    string Name,
    string? Gis = null,
    bool OffRoad = false,
    RecipeCrossing? Crossing = null,
    RecipeAlong? Along = null,
    string? Description = null,
    string? Region = null,
    bool Edge = false);

/// <summary>A named group of places. If a recipe has any, every place names the <see cref="Id"/> of exactly one.</summary>
internal sealed record RecipeRegion(string Id, string Name);

/// <summary>Where the road between two places crosses the river of this name.</summary>
internal sealed record RecipeCrossing(IReadOnlyList<string> Road, string River);

/// <summary>
/// This fraction of the way from the first place to the second, along the road between them (<see cref="Road"/>) or
/// along the straight line a cross-country route would take (<see cref="CrossCountry"/>), which puts it off the road.
/// </summary>
internal sealed record RecipeAlong(double Fraction, IReadOnlyList<string>? Road = null, IReadOnlyList<string>? CrossCountry = null);

/// <summary>
/// A route between two places. Its <see cref="Way"/> is "road", following the road network, or "crossCountry",
/// straight from one place to the other.
/// </summary>
internal sealed record RecipeRoute(IReadOnlyList<string> Between, string Way, string Terrain, double Danger);

/// <summary>
/// Journeys the books date, on the calendar in the file <see cref="Calendar"/>, that travel days are calibrated against,
/// in order, and those deliberately left <see cref="Uncalibrated"/>, which the tool doesn't read.
/// </summary>
internal sealed record RecipeCalibration(
    string Calendar,
    IReadOnlyList<RecipeJourney> Journeys,
    IReadOnlyList<RecipeUncalibratedJourney>? Uncalibrated = null);

/// <summary>
/// One dated journey: its stops in order, the <see cref="Source"/> its dates come from, and who made it. The tool reads only
/// the stops, but a recipe must say where each journey's dates come from (spec of milestone 5, "The map").
/// </summary>
internal sealed record RecipeJourney(IReadOnlyList<RecipeStop> Stops, string Source, string? Travellers = null);

/// <summary>
/// A journey the books date that travel days are not calibrated against, kept in the recipe with the
/// <see cref="Reason"/> it is left out, so that no one adds it later without knowing why, and like a calibrated one, the
/// <see cref="Source"/> of its dates. It neither sets nor checks any route's days.
/// </summary>
internal sealed record RecipeUncalibratedJourney(IReadOnlyList<RecipeStop> Stops, string Reason, string Source, string? Travellers = null);

/// <summary>
/// A place on the calibrated journey, with the date the books give for it, if any, and what happened there in our
/// own words. The tool reads only the place and the date.
/// </summary>
internal sealed record RecipeStop(string Place, string? Date = null, string? Event = null);
