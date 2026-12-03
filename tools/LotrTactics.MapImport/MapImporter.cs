using System.Globalization;
using System.Text;
using System.Text.Json;
using LotrTactics.Core.Maps;

namespace LotrTactics.MapImport;

/// <summary>The files an import writes: the map, which may be committed, and the positions, which must not be.</summary>
public sealed record ImportResult(string MapPath, string MapJson, string PositionsPath, string PositionsJson, IReadOnlyList<string> Report);

/// <summary>
/// Turns place, road and river layers into a map of places and routes, as an import recipe describes (design §5).
/// The map holds only places, routes, terrain, danger and travel days. Coordinates and route lines go to a separate
/// positions file, because they come from the layers, which may not be published.
/// </summary>
public static class MapImporter
{
    public const string FetchHint = "Fetch the map layers with tools/fetch-map-data.ps1.";

    /// <exception cref="MapImportException">The recipe or a layer is missing, or the recipe cannot be carried out.</exception>
    public static ImportResult Import(string recipePath)
    {
        ArgumentNullException.ThrowIfNull(recipePath);

        var recipe = Recipe.Load(recipePath);
        string directory = Path.GetDirectoryName(Path.GetFullPath(recipePath))!;
        string Resolve(string relative) => Path.GetFullPath(Path.Combine(directory, relative));

        var layers = new[] { recipe.Layers.Places, recipe.Layers.Roads, recipe.Layers.Rivers }.Select(Resolve).ToList();
        foreach (string layer in layers)
        {
            foreach (string extension in new[] { ".shp", ".dbf" })
            {
                if (!File.Exists(layer + extension))
                {
                    throw new MapImportException($"The map layer file '{layer + extension}' is missing. {FetchHint}");
                }
            }
        }

        var placeLayer = Shapefile.Read(layers[0]);
        var roads = new RoadNetwork(Shapefile.Read(layers[1]).SelectMany(f => f.Parts), recipe.JoinMetres);
        var rivers = Shapefile.Read(layers[2]);

        var located = new Dictionary<string, LocatedPlace>(StringComparer.Ordinal);
        var byHand = new List<RecipePlace>();
        foreach (var place in recipe.Places)
        {
            if (recipe.Places.Count(p => string.Equals(p.Id, place.Id, StringComparison.Ordinal)) > 1)
            {
                throw new MapImportException($"The place id '{place.Id}' is used twice.");
            }

            if (new object?[] { place.Gis, place.Crossing, place.Along }.Count(how => how is not null) != 1)
            {
                throw new MapImportException($"The place '{place.Id}' needs exactly one of \"gis\", \"crossing\" and \"along\".");
            }

            if (place.Along is { } along && (along.Road is null) == (along.CrossCountry is null))
            {
                throw new MapImportException($"The place '{place.Id}' lies along a way, so it needs exactly one of \"road\" and \"crossCountry\".");
            }

            if (place.Gis is not null)
            {
                located.Add(place.Id, LocateFromLayer(place, placeLayer, roads, recipe.MaxSnapMetres));
            }
            else
            {
                byHand.Add(place);
            }
        }

        // A place added by hand hangs off the way between two other places, which must be placed first.
        while (byHand.Count > 0)
        {
            var ready = byHand.Find(p => EndsOf(p).All(located.ContainsKey))
                ?? throw new MapImportException(
                    $"The place '{byHand[0].Id}' lies on the way between '{string.Join("' and '", EndsOf(byHand[0]))}', which are not both places that can be placed first.");
            located.Add(ready.Id, LocateByHand(ready, located, roads, rivers));
            byHand.Remove(ready);
        }

        var traced = recipe.Routes.Select((route, i) => Trace(route, i, located, roads)).ToList();
        var (days, kmPerDay) = Calibration.TravelDays(recipe, traced, Resolve);
        var routes = traced.Select((r, i) => r with { Route = r.Route with { TravelDays = days[i] } }).ToList();

        var map = Validate(recipe, routes);
        return new ImportResult(
            Resolve(recipe.Map),
            MapJson(map),
            Resolve(recipe.Positions),
            PositionsJson(map, recipe.Places.Select(p => located[p.Id]).ToList(), routes, Backdrop(rivers, located.Values, routes)),
            Report(map, routes, kmPerDay, Resolve(recipe.Map), Resolve(recipe.Positions)));
    }

    private static LocatedPlace LocateFromLayer(RecipePlace place, IReadOnlyList<Feature> layer, RoadNetwork roads, double maxSnapMetres)
    {
        var matches = layer.Where(f => string.Equals(f.Name, place.Gis, StringComparison.Ordinal)).ToList();
        if (matches.Count != 1)
        {
            throw new MapImportException(matches.Count == 0
                ? $"The place '{place.Id}' should be '{place.Gis}' in the place layer, which has no place of that name."
                : $"The place '{place.Id}' should be '{place.Gis}' in the place layer, which has {matches.Count} places of that name.");
        }

        var source = matches[0].Parts[0][0];
        if (place.OffRoad)
        {
            return new LocatedPlace(place.Id, source, source, null);
        }

        var location = roads.Locate(source);
        if (location.Distance > maxSnapMetres)
        {
            throw new MapImportException(
                $"The place '{place.Id}' is {Metres(location.Distance)} m from the nearest road, more than the {Metres(maxSnapMetres)} m it may be snapped. Mark it \"offRoad\" if it lies off the roads.");
        }

        return new LocatedPlace(place.Id, source, location.At, roads.Insert(location));
    }

    /// <summary>The two places whose road or straight way a place added by hand lies on.</summary>
    private static IReadOnlyList<string> EndsOf(RecipePlace place) => place.Crossing?.Road ?? place.Along?.Road ?? place.Along?.CrossCountry ?? [];

    private static LocatedPlace LocateByHand(
        RecipePlace place, Dictionary<string, LocatedPlace> located, RoadNetwork roads, IReadOnlyList<Feature> rivers)
    {
        var ends = EndsOf(place);
        if (ends.Count != 2)
        {
            throw new MapImportException($"The place '{place.Id}' must lie on the way between exactly two places, but names {ends.Count}.");
        }

        var (from, to) = (located[ends[0]], located[ends[1]]);
        if (place.Along is { CrossCountry: not null } straight)
        {
            double t = Fraction(straight, $"The place '{place.Id}' lies on the straight way from '{from.Id}' to '{to.Id}'");
            return new LocatedPlace(place.Id, null, from.At.Towards(to.At, t), null);
        }

        foreach (var end in new[] { from, to }.Where(e => e.Node is null))
        {
            throw new MapImportException($"The place '{place.Id}' lies on a road from '{end.Id}', but '{end.Id}' is off the road.");
        }

        string onRoad = $"The place '{place.Id}' lies on the road from '{from.Id}' to '{to.Id}'";
        var path = roads.ShortestPath(from.Node!.Value, to.Node!.Value)
            ?? throw new MapImportException($"{onRoad}, but no road leads from '{from.Id}' to '{to.Id}'.");

        double distance;
        if (place.Crossing is { River: var river })
        {
            var lines = rivers.Where(f => string.Equals(f.Name, river, StringComparison.Ordinal)).SelectMany(f => f.Parts).ToList();
            if (lines.Count == 0)
            {
                throw new MapImportException($"{onRoad} where it crosses a river, but the river layer has no river named '{river}'.");
            }

            var crossings = Geometry.Crossings(path.Points, lines);
            if (crossings.Count != 1)
            {
                throw new MapImportException($"{onRoad} where it crosses a river, but that road crosses the river '{river}' {crossings.Count} times.");
            }

            distance = crossings[0];
        }
        else
        {
            distance = Fraction(place.Along!, onRoad) * path.Length;
        }

        int node = roads.InsertAlong(path, distance);
        return new LocatedPlace(place.Id, null, roads.PointOf(node), node);
    }

    /// <exception cref="MapImportException">The fraction does not lie between the ends; <paramref name="where"/> says where the place is.</exception>
    private static double Fraction(RecipeAlong along, string where) =>
        along.Fraction is > 0 and < 1
            ? along.Fraction
            : throw new MapImportException($"{where}, so its fraction of the way must be more than 0 and less than 1, but is {along.Fraction}.");

    /// <summary>Follows a route through the layers. Its travel days are left at 0 for <see cref="Calibration"/> to set.</summary>
    private static TracedRoute Trace(RecipeRoute route, int index, Dictionary<string, LocatedPlace> places, RoadNetwork roads)
    {
        string where = $"routes[{index}]";
        if (route.Between.Count != 2)
        {
            throw new MapImportException($"{where}.between must name exactly two places, but names {route.Between.Count}.");
        }

        var ends = route.Between.Select(id => places.TryGetValue(id, out var place)
            ? place
            : throw new MapImportException($"{where} leads to '{id}', which is not a place in the recipe.")).ToList();
        string id = $"{ends[0].Id}-{ends[1].Id}";

        IReadOnlyList<Point> line;
        double length;
        switch (route.Way)
        {
            case "road":
                foreach (var end in ends.Where(e => e.Node is null))
                {
                    throw new MapImportException($"{where} follows the road, but '{end.Id}' is off the road.");
                }

                var path = roads.ShortestPath(ends[0].Node!.Value, ends[1].Node!.Value)
                    ?? throw new MapImportException($"{where}: no road leads from '{ends[0].Id}' to '{ends[1].Id}'.");
                (line, length) = (path.Points, path.Length);
                break;
            case "crossCountry":
                (line, length) = ([ends[0].At, ends[1].At], ends[0].At.DistanceTo(ends[1].At));
                break;
            default:
                throw new MapImportException($"{where}.way must be \"road\" or \"crossCountry\", but is '{route.Way}'.");
        }

        return new TracedRoute(new Route(id, ends[0].Id, ends[1].Id, 0, route.Terrain, route.Danger), line, length);
    }

    /// <summary>Checks the result as scenarios will load it.</summary>
    private static Map Validate(Recipe recipe, List<TracedRoute> routes)
    {
        try
        {
            return new Map(
                recipe.Name,
                recipe.Places.Select(p => new Place(p.Id, p.Name, p.Description, p.Region, p.Edge)).ToList(),
                routes.Select(r => r.Route).ToList(),
                [.. (recipe.Regions ?? []).Select(r => new Region(r.Id, r.Name))]);
        }
        catch (ArgumentException e)
        {
            throw new MapImportException($"The imported map would not be valid: {e.Message}", e);
        }
    }

    private static string MapJson(Map map)
    {
        var json = new StringBuilder();
        json.Append("{\n");
        json.Append($"  \"name\": {Text(map.Name)},\n");
        if (map.Regions.Count > 0)
        {
            json.Append("  \"regions\": [");
            json.AppendJoin(",", map.Regions.Select(r => $"\n    {{ \"id\": {Text(r.Id)}, \"name\": {Text(r.Name)} }}"));
            json.Append("\n  ],\n");
        }

        json.Append("  \"places\": [");
        json.AppendJoin(",", map.Places.Select(p =>
            $"\n    {{ \"id\": {Text(p.Id)}, \"name\": {Text(p.Name)}" +
            (p.Region is null ? "" : $", \"region\": {Text(p.Region)}") +
            (p.Edge ? ", \"edge\": true" : "") +
            (p.Description is null ? "" : $", \"description\": {Text(p.Description)}") + " }"));
        json.Append(map.Places.Count > 0 ? "\n  ],\n" : "],\n");
        json.Append("  \"routes\": [");
        json.AppendJoin(",", map.Routes.Select(r =>
            $"\n    {{ \"id\": {Text(r.Id)}, \"between\": [{Text(r.PlaceA)}, {Text(r.PlaceB)}], " +
            $"\"travelDays\": {r.TravelDays.ToString("0.0", CultureInfo.InvariantCulture)}, \"terrain\": {Text(r.Terrain)}, " +
            $"\"danger\": {r.Danger.ToString(CultureInfo.InvariantCulture)} }}"));
        json.Append(map.Routes.Count > 0 ? "\n  ]\n" : "]\n");
        json.Append("}\n");
        return json.ToString();
    }

    /// <summary>
    /// The rivers a viewer draws behind the map (design §11): every river within the area the places and route lines
    /// span, widened on every side by a quarter of its longer side, cut at its edges and simplified to a thousandth of
    /// that side, which a drawing can't show anyway.
    /// </summary>
    private static List<(string? Name, List<Point> Line)> Backdrop(
        IReadOnlyList<Feature> rivers, IEnumerable<LocatedPlace> places, IEnumerable<TracedRoute> routes)
    {
        var spanned = Bounds.Around(places.Select(p => p.At).Concat(routes.SelectMany(r => r.Line)));
        double side = Math.Max(spanned.LongerSide, 1);
        var area = spanned.Widened(side / 4);
        return
        [
            .. rivers.SelectMany(river => river.Parts
                .SelectMany(part => Geometry.Clip(part, area))
                .Select(piece => (river.Name, Geometry.Simplify(piece, side / 1000)))),
        ];
    }

    private static string PositionsJson(
        Map map, List<LocatedPlace> places, List<TracedRoute> routes, List<(string? Name, List<Point> Line)> rivers)
    {
        var json = new StringBuilder();
        json.Append("{\n");
        json.Append($"  \"map\": {Text(map.Name)},\n");
        json.Append("  \"note\": \"Coordinates in metres, taken from the map layers. Never commit this file (docs/design.md, section 13).\",\n");
        json.Append("  \"places\": [");
        json.AppendJoin(",", places.Select(p => p.Source is { } source
            ? $"\n    {{ \"id\": {Text(p.Id)}, \"at\": {Coordinates(p.At)}, \"source\": {Coordinates(source)}, \"snapMetres\": {Number(source.DistanceTo(p.At))} }}"
            : $"\n    {{ \"id\": {Text(p.Id)}, \"at\": {Coordinates(p.At)} }}"));
        json.Append(places.Count > 0 ? "\n  ],\n" : "],\n");
        json.Append("  \"routes\": [");
        json.AppendJoin(",", routes.Select(r =>
            $"\n    {{ \"id\": {Text(r.Route.Id)}, \"lengthMetres\": {Number(r.Length)}, \"line\": [{string.Join(", ", r.Line.Select(Coordinates))}] }}"));
        json.Append(routes.Count > 0 ? "\n  ],\n" : "],\n");
        json.Append("  \"rivers\": [");
        json.AppendJoin(",", rivers.Select(r =>
            $"\n    {{ {(r.Name is { } name ? $"\"name\": {Text(name)}, " : "")}\"line\": [{string.Join(", ", r.Line.Select(Coordinates))}] }}"));
        json.Append(rivers.Count > 0 ? "\n  ]\n" : "]\n");
        json.Append("}\n");
        return json.ToString();
    }

    private static List<string> Report(
        Map map, List<TracedRoute> routes, IReadOnlyDictionary<string, double> kmPerDay, string mapPath, string positionsPath) =>
    [
        $"Imported {map.Places.Count} places and {map.Routes.Count} routes into {mapPath}.",
        $"Positions, which must stay out of git, went to {positionsPath}.",
        .. routes.Select(r => string.Create(
            CultureInfo.InvariantCulture,
            $"  {r.Route.Id,-32} {r.Length / 1000,6:0.0} km {r.Route.TravelDays,5:0.0} days  {r.Route.Terrain}")),
        "Paces:",
        .. map.Routes.Select(r => r.Terrain).Distinct().Select(t => string.Create(CultureInfo.InvariantCulture, $"  {t,-10} {kmPerDay[t],5:0.0} km a day")),
    ];

    private static string Text(string value) => JsonSerializer.Serialize(value);

    private static string Coordinates(Point p) => $"[{Number(p.X)}, {Number(p.Y)}]";

    /// <summary>Metres to the nearest tenth, written the same on every machine.</summary>
    private static string Number(double metres) => (Math.Round(metres, 1) + 0.0).ToString("0.#", CultureInfo.InvariantCulture);

    private static string Metres(double metres) => Math.Round(metres).ToString("0", CultureInfo.InvariantCulture);

    /// <summary>
    /// A recipe place with its point in the place layer (<see cref="Source"/>, null for a place added by hand), where
    /// it ends up (<see cref="At"/>) and its road node, if it is on the road.
    /// </summary>
    private sealed record LocatedPlace(string Id, Point? Source, Point At, int? Node);
}

/// <summary>A route as the layers trace it: its line, and its length in metres along that line.</summary>
internal sealed record TracedRoute(Route Route, IReadOnlyList<Point> Line, double Length);
