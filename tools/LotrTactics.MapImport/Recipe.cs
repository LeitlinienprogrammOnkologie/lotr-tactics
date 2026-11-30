using System.Text.Json;
using System.Text.Json.Serialization;

namespace LotrTactics.MapImport;

/// <summary>
/// An import recipe, data/maps/*.import.json: which layers to read, which places to take from them or add by hand,
/// and which routes join them. It holds names and choices only, never coordinates, so it can be committed.
/// <code>
/// {
///   "name": "...",
///   "layers": { "places": "../gis/me-gis/Combined_Placenames", "roads": "...", "rivers": "..." },
///   "map": "road-to-rivendell.json",
///   "positions": "../gis/positions/road-to-rivendell.json",
///   "maxSnapMetres": 6000,
///   "joinMetres": 500,
///   "kmPerDay": { "road": 25, "forest": 10 },
///   "places": [
///     { "id": "...", "name": "...", "gis": "Name in the place layer" },
///     { "id": "...", "name": "...", "gis": "...", "offRoad": true },
///     { "id": "...", "name": "...", "crossing": { "road": ["place-id", "place-id"], "river": "River name" } },
///     { "id": "...", "name": "...", "along": { "road": ["place-id", "place-id"], "fraction": 0.25 } }
///   ],
///   "routes": [ { "between": ["place-id", "place-id"], "way": "road", "terrain": "road", "danger": 0 } ]
/// }
/// </code>
/// Paths are relative to the recipe. A layer is named without its extension; the tool reads its .shp and .dbf.
/// A place on the road is snapped to the nearest road if that is no farther than maxSnapMetres. Road lines whose end
/// stops within joinMetres of another road are joined to it. A route's travel days are its length in the layers
/// divided by its terrain's kmPerDay, to the nearest tenth of a day and at least 0.1.
/// </summary>
internal sealed record Recipe(
    string Name,
    RecipeLayers Layers,
    string Map,
    string Positions,
    double MaxSnapMetres,
    double JoinMetres,
    IReadOnlyDictionary<string, double> KmPerDay,
    IReadOnlyList<RecipePlace> Places,
    IReadOnlyList<RecipeRoute> Routes)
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
/// added by hand where a road crosses a river (<see cref="Crossing"/>) or part of the way along a road
/// (<see cref="Along"/>). A place from the layer is snapped to the nearest road unless it is <see cref="OffRoad"/>.
/// </summary>
internal sealed record RecipePlace(
    string Id,
    string Name,
    string? Gis = null,
    bool OffRoad = false,
    RecipeCrossing? Crossing = null,
    RecipeAlong? Along = null);

/// <summary>Where the road between two places crosses the river of this name.</summary>
internal sealed record RecipeCrossing(IReadOnlyList<string> Road, string River);

/// <summary>This fraction of the way along the road from the first place to the second.</summary>
internal sealed record RecipeAlong(IReadOnlyList<string> Road, double Fraction);

/// <summary>
/// A route between two places. Its <see cref="Way"/> is "road", following the road network, or "crossCountry",
/// straight from one place to the other.
/// </summary>
internal sealed record RecipeRoute(IReadOnlyList<string> Between, string Way, string Terrain, double Danger);
