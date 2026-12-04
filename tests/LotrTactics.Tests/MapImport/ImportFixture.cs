using System.Globalization;
using System.Text.Json;
using LotrTactics.Core.Maps;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Build;
using ImportProgram = LotrTactics.MapImport.Program;

namespace LotrTactics.Tests.MapImport;

/// <summary>
/// A small invented world written as shapefile layers into a fresh temporary directory, with an import recipe beside
/// it. All lengths are in metres.
/// <code>
///                (6000,8000)                       Farfield (12000,20000), far from any road
///                  /    \
///   Swift river  -/------\-- Cross Road meets the Kingsway at (9000,4000) and ends at Northcross (9000,6000)
///   at x=3000    /        \
///   Ashby (0,0) /          \ Brindle (12000,0) ---- (18000,0) ---- (21000,0) ---- Carrow (24000,0)
///                                                       |               : 300 m gap
///                                                   Mill Lane        Gap Lane
///                                                       |               |
///                                                Dunholt (18000,-9000)  Endby (21000,-6000)
/// </code>
/// The Kingsway runs Ashby, (6000,8000), Brindle, Carrow: 20 km of road from Ashby to Brindle where a straight
/// line is 12 km. The Swift crosses it once, at (3000,4000). Mill Lane starts on the Kingsway part-way along a
/// segment. Gap Lane stops 300 m short of it. Lonely lies 50 km from any road.
/// </summary>
internal sealed class ImportFixture : IDisposable
{
    public static readonly (string Name, double X, double Y)[] Places =
    [
        ("Ashby", -300, 0),
        ("Brindle", 12000, -250),
        ("Carrow", 24000, 100),
        ("Dunholt", 18000, -9000),
        ("Endby", 21000, -6000),
        ("Northcross", 9000, 6000),
        ("Farfield", 12000, 20000),
        ("Lonely", 50000, 50000),
        ("Twin", 0, -5000),
        ("Twin", 24000, -5000),
    ];

    public static readonly (string Name, (double X, double Y)[][] Parts)[] Roads =
    [
        ("Kingsway", [[(0, 0), (6000, 8000), (12000, 0), (24000, 0)]]),
        ("Mill Lane", [[(18000, 0), (18000, -9000)]]),
        ("Gap Lane", [[(21000, -6000), (21000, -300)]]),
        ("Cross Road", [[(9000, 2000), (9000, 6000)]]),
    ];

    public static readonly (string Name, (double X, double Y)[][] Parts)[] Rivers =
    [
        ("Swift", [[(3000, -5000), (3000, 12000)]]),
        ("Brook", [[(30000, -5000), (30000, 5000)]]),
    ];

    private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory("lotr-tactics-import-");

    public ImportFixture(bool withLayers = true)
    {
        Directory.CreateDirectory(GisDirectory);
        if (withLayers)
        {
            ShapefileWriter.WritePoints(Path.Combine(GisDirectory, "places"), Places);
            ShapefileWriter.WriteLines(Path.Combine(GisDirectory, "roads"), Roads);
            ShapefileWriter.WriteLines(Path.Combine(GisDirectory, "rivers"), Rivers);
        }
    }

    public string GisDirectory => Path.Combine(_directory.FullName, "gis");

    public string RecipePath => Path.Combine(_directory.FullName, "recipe.json");

    public string MapPath => Path.Combine(_directory.FullName, "out", "map.json");

    public string PositionsPath => Path.Combine(_directory.FullName, "out", "positions.json");

    /// <summary>Roads and lanes go 10 km a day, the moor 5 km.</summary>
    public const string DefaultKmPerDay = """{ "road": 10, "lane": 10, "moor": 5 }""";

    /// <summary>
    /// Writes a recipe with these places and routes (the inside of their JSON arrays) and runs the import tool on it.
    /// <paramref name="kmPerDay"/> is the recipe's object of paces, or null to leave it out,
    /// <paramref name="calibration"/> its calibration object, if any, and <paramref name="regions"/> the inside of its
    /// array of regions, or null to leave it out.
    /// </summary>
    public (int Exit, string Output, string Error) Import(
        string places,
        string routes = "",
        double maxSnapMetres = 1000,
        double joinMetres = 500,
        string? kmPerDay = DefaultKmPerDay,
        string? calibration = null,
        string? regions = null)
    {
        File.WriteAllText(RecipePath, Recipe(places, routes, maxSnapMetres, joinMetres, kmPerDay, calibration, regions));
        return Run(RecipePath);
    }

    /// <summary>
    /// A calibration object on the Shire calendar for one journey through these stops, each a place id and the date
    /// the books give for it, or null for none.
    /// </summary>
    public static string Journey(params (string Place, string? Date)[] stops) => Journeys(stops);

    /// <summary>A calibration object on the Shire calendar for these journeys, in order, each given as its stops.</summary>
    public static string Journeys(params (string Place, string? Date)[][] journeys) =>
        $$"""
        {
          "calendar": "{{RepoPaths.At("data", "calendars", "shire-reckoning.json").Replace('\\', '/')}}",
          "journeys": [ {{string.Join(", ", journeys.Select((stops, i) => JourneyJson($"Travellers {i + 1}", stops)))}} ]
        }
        """;

    private static string JourneyJson(string travellers, (string Place, string? Date)[] stops) =>
        $$"""{ "travellers": "{{travellers}}", "source": "The tale of {{travellers}}", "stops": [ {{string.Join(", ", stops.Select(s => s.Date is null
            ? $$"""{ "place": "{{s.Place}}" }"""
            : $$"""{ "place": "{{s.Place}}", "date": "{{s.Date}}", "event": "Something happens at {{s.Place}}." }"""))}} ] }""";

    public static (int Exit, string Output, string Error) Run(params string[] args)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        int exit = ImportProgram.Run(args, output, error);
        return (exit, output.ToString(), error.ToString());
    }

    /// <summary>The imported map, loaded as scenarios load it.</summary>
    public Map LoadMap() => MapFile.Load(MapPath);

    /// <summary>The imported positions file.</summary>
    public JsonElement LoadPositions() => JsonDocument.Parse(File.ReadAllText(PositionsPath)).RootElement;

    /// <summary>Where the positions file puts the place <paramref name="id"/>.</summary>
    public (double X, double Y) PositionOf(string id)
    {
        var place = LoadPositions().GetProperty("places").EnumerateArray().Single(p => p.GetProperty("id").GetString() == id);
        var at = place.GetProperty("at");
        return (at[0].GetDouble(), at[1].GetDouble());
    }

    public void Dispose() => _directory.Delete(recursive: true);

    private static string Recipe(
        string places, string routes, double maxSnapMetres, double joinMetres, string? kmPerDay, string? calibration, string? regions) =>
        $$"""
        {
          "name": "Fixture map",
          "layers": { "places": "gis/places", "roads": "gis/roads", "rivers": "gis/rivers" },
          "map": "out/map.json",
          "positions": "out/positions.json",
          "maxSnapMetres": {{maxSnapMetres.ToString(CultureInfo.InvariantCulture)}},
          "joinMetres": {{joinMetres.ToString(CultureInfo.InvariantCulture)}},
          {{(kmPerDay is null ? "" : $"\"kmPerDay\": {kmPerDay},")}}
          {{(calibration is null ? "" : $"\"calibration\": {calibration},")}}
          {{(regions is null ? "" : $"\"regions\": [ {regions} ],")}}
          "places": [ {{places}} ],
          "routes": [ {{routes}} ]
        }
        """;
}
