using System.Text.Json.Serialization;
using LotrTactics.Core.Maps;

namespace LotrTactics.Core.Scenarios;

/// <summary>
/// Loads a map file, which scenarios share by referencing it:
/// <code>
/// {
///   "name": "...",
///   "regions": [ { "id": "...", "name": "..." } ],
///   "places": [ { "id": "...", "name": "...", "region": "region-id", "edge": true, "description": "..." } ],
///   "routes": [ { "id": "...", "between": ["place-id", "place-id"], "travelDays": 1.5, "terrain": "road", "danger": 0 } ]
/// }
/// </code>
/// A place's description is optional: what the place is, for a viewer to show. Routes are travelled in either direction. Travel days may be fractions and must be more than 0. Terrain is any
/// name the map chooses, and danger is a number from 0 up.
/// <para>
/// Regions are optional, named groups of places (design §5). If the map declares any, every place names exactly one of
/// them, edge places too, and if it declares none, no place may. An edge place (<c>"edge": true</c>, false if left out)
/// stands for a land beyond the theatre: an ordinary place, except that no army can capture it.
/// </para>
/// </summary>
public static partial class MapFile
{
    private static readonly MapJson Context = new(DataFile.NewOptions());

    /// <exception cref="ScenarioException">The file is missing or does not describe a valid map.</exception>
    public static Map Load(string path)
    {
        ArgumentNullException.ThrowIfNull(path);

        return Read(path, DataFile.ReadFile);
    }

    /// <summary>Reads the map file at <paramref name="path"/> through <paramref name="read"/>, as <see cref="ScenarioFile.Parse"/> does.</summary>
    /// <exception cref="ScenarioException">The file is missing or does not describe a valid map.</exception>
    internal static Map Read(string path, Func<string, string?> read) =>
        Parse(path, DataFile.Text(read, path, "map"));

    /// <summary>Reads a map from <paramref name="json"/>, the text of the map file <paramref name="name"/>.</summary>
    /// <param name="name">The file's name, for error messages.</param>
    /// <exception cref="ScenarioException">The text does not describe a valid map.</exception>
    public static Map Parse(string name, string json)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(json);

        var data = DataFile.Parse(name, json, "map", Context.MapData);
        try
        {
            var places = data.Places.Select(p => new Place(p.Id, p.Name, p.Description, p.Region, p.Edge)).ToList();
            var routes = data.Routes.Select((r, i) => ToRoute(r, i)).ToList();
            return new Map(data.Name, places, routes, [.. (data.Regions ?? []).Select(r => new Region(r.Id, r.Name))]);
        }
        catch (ArgumentException e)
        {
            throw new ScenarioException($"The map file '{name}' is not valid: {e.Message}", e);
        }
    }

    private static Route ToRoute(RouteData route, int index) =>
        route.Between.Count == 2
            ? new Route(route.Id, route.Between[0], route.Between[1], route.TravelDays, route.Terrain, route.Danger)
            : throw new ArgumentException($"routes[{index}].between must name exactly two places, but names {route.Between.Count}.");

    private sealed record MapData(
        string Name, IReadOnlyList<PlaceData> Places, IReadOnlyList<RouteData> Routes, IReadOnlyList<RegionData>? Regions = null);

    private sealed record PlaceData(string Id, string Name, string? Description = null, string? Region = null, bool Edge = false);

    private sealed record RegionData(string Id, string Name);

    private sealed record RouteData(string Id, IReadOnlyList<string> Between, decimal TravelDays, string Terrain, double Danger);

    /// <summary>The source-generated metadata for reading a map file, used with <see cref="DataFile.NewOptions"/>.</summary>
    [JsonSerializable(typeof(MapData))]
    private sealed partial class MapJson : JsonSerializerContext;
}
