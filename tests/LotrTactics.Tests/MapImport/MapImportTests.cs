using System.Diagnostics;
using LotrTactics.Core.Maps;
using ImportProgram = LotrTactics.MapImport.Program;

namespace LotrTactics.Tests.MapImport;

/// <summary>
/// The one-off import tool (design §5) on the invented world of <see cref="ImportFixture"/>: it turns place, road
/// and river layers into a map of places and routes, plus a separate file of positions.
/// </summary>
public class MapImportTests
{
    private const string AshbyAndBrindle =
        """
        { "id": "ashby", "name": "Ashby", "gis": "Ashby" },
        { "id": "brindle", "name": "Brindle", "gis": "Brindle" }
        """;

    [Theory]
    [InlineData("places.shp")]
    [InlineData("places.dbf")]
    [InlineData("roads.shp")]
    [InlineData("roads.dbf")]
    [InlineData("rivers.shp")]
    [InlineData("rivers.dbf")]
    public void AMissingLayerFailsWithHowToFetchIt(string file)
    {
        using var gis = new ImportFixture();
        File.Delete(Path.Combine(gis.GisDirectory, file));

        var (exit, output, error) = gis.Import(AshbyAndBrindle);

        Assert.Equal(ImportProgram.ImportError, exit);
        Assert.Empty(output);
        Assert.Contains(file, error, StringComparison.Ordinal);
        Assert.Contains("tools/fetch-map-data.ps1", error, StringComparison.Ordinal);
        Assert.False(File.Exists(gis.MapPath));
    }

    [Fact]
    public void PlacesFromTheLayerAndARoadRouteBetweenThemMakeTheMap()
    {
        using var gis = new ImportFixture();

        var (exit, _, error) = gis.Import(
            AshbyAndBrindle,
            """{ "between": ["ashby", "brindle"], "way": "road", "terrain": "road", "danger": 1 }""");

        Assert.Equal((ImportProgram.Success, ""), (exit, error));
        var map = gis.LoadMap();
        Assert.Equal("Fixture map", map.Name);
        Assert.Equal([new Place("ashby", "Ashby"), new Place("brindle", "Brindle")], map.Places);
        Assert.Equal([new Route("ashby-brindle", "ashby", "brindle", 2.0m, "road", 1)], map.Routes);
    }

    [Fact]
    public void APlacesDescriptionGoesFromTheRecipeToTheMapAndAPlaceWithoutOneHasNone()
    {
        using var gis = new ImportFixture();

        var (exit, _, error) = gis.Import(
            """
            { "id": "ashby", "name": "Ashby", "gis": "Ashby", "description": "A market town at the end of the Kingsway." },
            { "id": "brindle", "name": "Brindle", "gis": "Brindle" }
            """,
            """{ "between": ["ashby", "brindle"], "way": "road", "terrain": "road", "danger": 1 }""");

        Assert.Equal((ImportProgram.Success, ""), (exit, error));
        Assert.Equal(
            [new Place("ashby", "Ashby", "A market town at the end of the Kingsway."), new Place("brindle", "Brindle")],
            gis.LoadMap().Places);
        Assert.Equal(1, File.ReadAllText(gis.MapPath).Split("\"description\"").Length - 1);
    }

    [Fact]
    public void RegionsAndEdgePlacesGoFromTheRecipeToTheMap()
    {
        using var gis = new ImportFixture();

        var (exit, _, error) = gis.Import(
            """
            { "id": "ashby", "name": "Ashby", "gis": "Ashby", "region": "downs", "description": "A market town at the end of the Kingsway." },
            { "id": "brindle", "name": "Brindle", "gis": "Brindle", "region": "downs" },
            { "id": "carrow", "name": "Carrow", "gis": "Carrow", "region": "beyond", "edge": true }
            """,
            """{ "between": ["ashby", "brindle"], "way": "road", "terrain": "road", "danger": 1 }""",
            regions: """{ "id": "downs", "name": "the Downs" }, { "id": "beyond", "name": "the East" }""");

        Assert.Equal((ImportProgram.Success, ""), (exit, error));
        var map = gis.LoadMap();
        Assert.Equal([new Region("downs", "the Downs"), new Region("beyond", "the East")], map.Regions);
        Assert.Equal(
            [
                new Place("ashby", "Ashby", "A market town at the end of the Kingsway.", "downs"),
                new Place("brindle", "Brindle", Region: "downs"),
                new Place("carrow", "Carrow", Region: "beyond", Edge: true),
            ],
            map.Places);
    }

    [Fact]
    public void ARecipeWithoutRegionsOrEdgePlacesImportsAMapThatMentionsNeither()
    {
        using var gis = new ImportFixture();

        gis.Import(AshbyAndBrindle);

        string map = File.ReadAllText(gis.MapPath);
        Assert.DoesNotContain("region", map, StringComparison.Ordinal);
        Assert.DoesNotContain("edge", map, StringComparison.Ordinal);
    }

    [Fact]
    public void ARecipeWithRegionsMustPutEveryPlaceInOne()
    {
        using var gis = new ImportFixture();

        var (exit, _, error) = gis.Import(AshbyAndBrindle, regions: """{ "id": "downs", "name": "the Downs" }""");

        Assert.Equal(ImportProgram.ImportError, exit);
        Assert.Contains("places[0].region must be present, because the map declares regions", error, StringComparison.Ordinal);
        Assert.False(File.Exists(gis.MapPath));
    }

    [Fact]
    public void ThePositionsFileHoldsTheRiversAroundTheMapClippedToItsEdgesForTheViewerToDraw()
    {
        using var gis = new ImportFixture();

        // Ashby, Brindle and the Kingsway between them span x 0 to 12 km and y 0 to 8 km. A quarter of the larger
        // side, 3 km, widens that on every side, so the Swift is cut at y -3 km and 11 km, and the Brook, at x 30 km,
        // is left out.
        gis.Import(AshbyAndBrindle, """{ "between": ["ashby", "brindle"], "way": "road", "terrain": "road", "danger": 0 }""");

        var rivers = gis.LoadPositions().GetProperty("rivers").EnumerateArray().ToList();
        var swift = Assert.Single(rivers);
        Assert.Equal("Swift", swift.GetProperty("name").GetString());
        Assert.Equal(
            ["[3000, -3000]", "[3000, 11000]"],
            swift.GetProperty("line").EnumerateArray().Select(p => p.GetRawText()));
        Assert.DoesNotContain("Swift", File.ReadAllText(gis.MapPath), StringComparison.Ordinal);
    }

    [Fact]
    public void PlacesAreSnappedToTheRoadAndTheirPositionsGoOnlyToThePositionsFile()
    {
        using var gis = new ImportFixture();

        gis.Import(AshbyAndBrindle, """{ "between": ["ashby", "brindle"], "way": "road", "terrain": "road", "danger": 0 }""");

        Assert.Equal((0, 0), gis.PositionOf("ashby"));
        Assert.Equal((12000, 0), gis.PositionOf("brindle"));
        var route = gis.LoadPositions().GetProperty("routes")[0];
        Assert.Equal(20000, route.GetProperty("lengthMetres").GetDouble());
        var line = route.GetProperty("line").EnumerateArray().Select(p => p.GetRawText()).ToList();
        Assert.Equal(("[0, 0]", "[12000, 0]"), (line[0], line[^1]));
        Assert.Contains("[6000, 8000]", line);
        string map = File.ReadAllText(gis.MapPath);
        Assert.DoesNotContain("6000", map, StringComparison.Ordinal);
        Assert.DoesNotContain("12000", map, StringComparison.Ordinal);
    }

    [Fact]
    public void APlaceTooFarFromAnyRoadFailsUnlessItIsMarkedOffRoad()
    {
        using var gis = new ImportFixture();

        var (exit, _, error) = gis.Import("""{ "id": "lonely", "name": "Lonely", "gis": "Lonely" }""");
        var (offRoadExit, _, offRoadError) = gis.Import("""{ "id": "lonely", "name": "Lonely", "gis": "Lonely", "offRoad": true }""");

        Assert.Equal(ImportProgram.ImportError, exit);
        Assert.Contains("lonely", error, StringComparison.Ordinal);
        Assert.Contains("offRoad", error, StringComparison.Ordinal);
        Assert.Equal((ImportProgram.Success, ""), (offRoadExit, offRoadError));
        Assert.Equal((50000, 50000), gis.PositionOf("lonely"));
    }

    [Theory]
    [InlineData("Brindle", "Dunholt", 1.5)] // Mill Lane starts part-way along a stretch of the Kingsway: 6 + 9 km.
    [InlineData("Brindle", "Northcross", 0.7)] // Cross Road crosses the Kingsway: 5 + 2 km.
    [InlineData("Carrow", "Endby", 0.9)] // Gap Lane stops 300 m short of the Kingsway: 3 + 0.3 + 5.7 km.
    public void RoadsThatMeetCrossOrNearlyTouchAreJoined(string from, string to, double days)
    {
        using var gis = new ImportFixture();

        var (exit, _, error) = gis.Import(
            $$"""
            { "id": "{{from.ToLowerInvariant()}}", "name": "{{from}}", "gis": "{{from}}" },
            { "id": "{{to.ToLowerInvariant()}}", "name": "{{to}}", "gis": "{{to}}" }
            """,
            $$"""{ "between": ["{{from.ToLowerInvariant()}}", "{{to.ToLowerInvariant()}}"], "way": "road", "terrain": "lane", "danger": 0 }""");

        Assert.Equal((ImportProgram.Success, ""), (exit, error));
        Assert.Equal((decimal)days, Assert.Single(gis.LoadMap().Routes).TravelDays);
    }

    [Fact]
    public void RoadsFartherApartThanTheJoinDistanceStayApart()
    {
        using var gis = new ImportFixture();

        var (exit, _, error) = gis.Import(
            """
            { "id": "carrow", "name": "Carrow", "gis": "Carrow" },
            { "id": "endby", "name": "Endby", "gis": "Endby" }
            """,
            """{ "between": ["carrow", "endby"], "way": "road", "terrain": "lane", "danger": 0 }""",
            joinMetres: 200);

        Assert.Equal(ImportProgram.ImportError, exit);
        Assert.Contains("no road leads from 'carrow' to 'endby'", error, StringComparison.Ordinal);
    }

    [Fact]
    public void APlaceCanBeAddedWhereTheRoadBetweenTwoPlacesCrossesARiver()
    {
        using var gis = new ImportFixture();

        var (exit, _, error) = gis.Import(
            AshbyAndBrindle + """
            , { "id": "swift-bridge", "name": "Swift Bridge", "crossing": { "road": ["ashby", "brindle"], "river": "Swift" } }
            """,
            """
            { "between": ["ashby", "swift-bridge"], "way": "road", "terrain": "road", "danger": 0 },
            { "between": ["swift-bridge", "brindle"], "way": "road", "terrain": "road", "danger": 0 }
            """);

        Assert.Equal((ImportProgram.Success, ""), (exit, error));
        Assert.Equal((3000, 4000), gis.PositionOf("swift-bridge"));
        Assert.Equal([0.5m, 1.5m], gis.LoadMap().Routes.Select(r => r.TravelDays));
    }

    [Theory]
    [InlineData("Brook", "crosses the river 'Brook' 0 times")]
    [InlineData("Lethe", "no river named 'Lethe'")]
    public void ACrossingMustBeWhereTheRoadCrossesTheRiverOnce(string river, string reason)
    {
        using var gis = new ImportFixture();

        var (exit, _, error) = gis.Import(
            AshbyAndBrindle + $$"""
            , { "id": "bridge", "name": "Bridge", "crossing": { "road": ["ashby", "brindle"], "river": "{{river}}" } }
            """);

        Assert.Equal(ImportProgram.ImportError, exit);
        Assert.Contains("'bridge'", error, StringComparison.Ordinal);
        Assert.Contains(reason, error, StringComparison.Ordinal);
    }

    [Fact]
    public void APlaceCanBeAddedPartWayAlongTheRoadBetweenTwoPlacesEvenOneAddedByHandLater()
    {
        using var gis = new ImportFixture();

        var (exit, _, error) = gis.Import(
            AshbyAndBrindle + """
            , { "id": "lookout", "name": "Lookout", "along": { "road": ["swift-bridge", "brindle"], "fraction": 0.5 } },
              { "id": "swift-bridge", "name": "Swift Bridge", "crossing": { "road": ["ashby", "brindle"], "river": "Swift" } }
            """,
            """{ "between": ["lookout", "brindle"], "way": "road", "terrain": "road", "danger": 0 }""");

        Assert.Equal((ImportProgram.Success, ""), (exit, error));
        Assert.Equal(["ashby", "brindle", "lookout", "swift-bridge"], gis.LoadMap().Places.Select(p => p.Id));
        Assert.Equal((7500, 6000), gis.PositionOf("lookout"));
        Assert.Equal(0.8m, Assert.Single(gis.LoadMap().Routes).TravelDays);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(1.5)]
    public void APlaceAlongARoadMustLieBetweenItsEnds(double fraction)
    {
        using var gis = new ImportFixture();

        var (exit, _, error) = gis.Import(
            AshbyAndBrindle + $$"""
            , { "id": "inn", "name": "Inn", "along": { "road": ["ashby", "brindle"], "fraction": {{fraction.ToString(System.Globalization.CultureInfo.InvariantCulture)}} } }
            """);

        Assert.Equal(ImportProgram.ImportError, exit);
        Assert.Contains("'inn'", error, StringComparison.Ordinal);
        Assert.Contains("more than 0 and less than 1", error, StringComparison.Ordinal);
    }

    [Fact]
    public void APlaceCanBeAddedOffTheRoadPartWayAlongTheStraightWayBetweenTwoPlaces()
    {
        using var gis = new ImportFixture();

        var (exit, _, error) = gis.Import(
            """
            { "id": "brindle", "name": "Brindle", "gis": "Brindle" },
            { "id": "heath", "name": "Heath", "along": { "crossCountry": ["brindle", "farfield"], "fraction": 0.25 } },
            { "id": "farfield", "name": "Farfield", "gis": "Farfield", "offRoad": true }
            """,
            """
            { "between": ["brindle", "heath"], "way": "crossCountry", "terrain": "moor", "danger": 0 },
            { "between": ["heath", "farfield"], "way": "crossCountry", "terrain": "moor", "danger": 0 }
            """);
        var (roadExit, _, roadError) = gis.Import(
            """
            { "id": "brindle", "name": "Brindle", "gis": "Brindle" },
            { "id": "heath", "name": "Heath", "along": { "crossCountry": ["brindle", "farfield"], "fraction": 0.25 } },
            { "id": "farfield", "name": "Farfield", "gis": "Farfield", "offRoad": true }
            """,
            """{ "between": ["brindle", "heath"], "way": "road", "terrain": "road", "danger": 0 }""");

        Assert.Equal((ImportProgram.Success, ""), (exit, error));
        // Brindle is snapped to the Kingsway at (12000,0), and Farfield is 20 km north of it: Heath is 5 km on.
        Assert.Equal((12000, 5000), gis.PositionOf("heath"));
        Assert.Equal([1.0m, 3.0m], gis.LoadMap().Routes.Select(r => r.TravelDays)); // 5 km and 15 km of moor at 5 km a day
        Assert.Equal(ImportProgram.ImportError, roadExit);
        Assert.Contains("'heath' is off the road", roadError, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("""{ "fraction": 0.5 }""")]
    [InlineData("""{ "road": ["ashby", "brindle"], "crossCountry": ["ashby", "brindle"], "fraction": 0.5 }""")]
    public void APlaceAlongAWayMustNameEitherTheRoadOrTheStraightWayCrossCountry(string along)
    {
        using var gis = new ImportFixture();

        var (exit, _, error) = gis.Import(AshbyAndBrindle + $$""", { "id": "inn", "name": "Inn", "along": {{along}} }""");

        Assert.Equal(ImportProgram.ImportError, exit);
        Assert.Contains("'inn'", error, StringComparison.Ordinal);
        Assert.Contains("exactly one of \"road\" and \"crossCountry\"", error, StringComparison.Ordinal);
    }

    /// <summary>Runs the built tool, map-import.dll beside the tests, with dotnet in a process of its own.</summary>
    private static async Task<(int ExitCode, string Output)> ImportInAnotherProcess(string recipePath)
    {
        string tool = Path.Combine(AppContext.BaseDirectory, "map-import.dll");
        var psi = new ProcessStartInfo(Environment.GetEnvironmentVariable("DOTNET_HOST_PATH") ?? "dotnet")
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        psi.ArgumentList.Add(tool);
        psi.ArgumentList.Add(recipePath);
        psi.Environment["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1";

        using var process = Process.Start(psi) ?? throw new InvalidOperationException("Could not start dotnet.");
        var stdout = process.StandardOutput.ReadToEndAsync();
        var stderr = process.StandardError.ReadToEndAsync();
        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(2));
        await process.WaitForExitAsync(timeout.Token);
        return (process.ExitCode, await stdout + await stderr);
    }

    [Fact]
    public void ACrossCountryRouteGoesStraightFromPlaceToPlaceAtItsTerrainsPace()
    {
        using var gis = new ImportFixture();

        var (exit, _, error) = gis.Import(
            """
            { "id": "brindle", "name": "Brindle", "gis": "Brindle" },
            { "id": "farfield", "name": "Farfield", "gis": "Farfield", "offRoad": true }
            """,
            """{ "between": ["brindle", "farfield"], "way": "crossCountry", "terrain": "moor", "danger": 2 }""");

        Assert.Equal((ImportProgram.Success, ""), (exit, error));
        Assert.Equal([new Route("brindle-farfield", "brindle", "farfield", 4.0m, "moor", 2)], gis.LoadMap().Routes);
        Assert.Equal("[[12000, 0], [12000, 20000]]", gis.LoadPositions().GetProperty("routes")[0].GetProperty("line").GetRawText());
    }

    [Fact]
    public void ARoadRouteCannotLeadToAPlaceOffTheRoad()
    {
        using var gis = new ImportFixture();

        var (exit, _, error) = gis.Import(
            """
            { "id": "brindle", "name": "Brindle", "gis": "Brindle" },
            { "id": "farfield", "name": "Farfield", "gis": "Farfield", "offRoad": true }
            """,
            """{ "between": ["brindle", "farfield"], "way": "road", "terrain": "road", "danger": 0 }""");

        Assert.Equal(ImportProgram.ImportError, exit);
        Assert.Contains("'farfield' is off the road", error, StringComparison.Ordinal);
    }

    [Fact]
    public async Task RunningTheImportTwiceInSeparateProcessesGivesIdenticalFiles()
    {
        using var gis = new ImportFixture();
        gis.Import(
            """
            { "id": "ashby", "name": "Ashby", "gis": "Ashby" },
            { "id": "swift-bridge", "name": "Swift Bridge", "crossing": { "road": ["ashby", "brindle"], "river": "Swift" } },
            { "id": "brindle", "name": "Brindle", "gis": "Brindle" },
            { "id": "northcross", "name": "Northcross", "gis": "Northcross" },
            { "id": "inn", "name": "Inn", "along": { "road": ["brindle", "endby"], "fraction": 0.4 } },
            { "id": "endby", "name": "Endby", "gis": "Endby" },
            { "id": "farfield", "name": "Farfield", "gis": "Farfield", "offRoad": true }
            """,
            """
            { "between": ["ashby", "swift-bridge"], "way": "road", "terrain": "road", "danger": 0 },
            { "between": ["swift-bridge", "brindle"], "way": "road", "terrain": "road", "danger": 0.5 },
            { "between": ["swift-bridge", "northcross"], "way": "road", "terrain": "lane", "danger": 1 },
            { "between": ["brindle", "inn"], "way": "road", "terrain": "road", "danger": 0 },
            { "between": ["inn", "endby"], "way": "road", "terrain": "lane", "danger": 0 },
            { "between": ["northcross", "farfield"], "way": "crossCountry", "terrain": "moor", "danger": 2 }
            """);
        byte[] map = File.ReadAllBytes(gis.MapPath);
        byte[] positions = File.ReadAllBytes(gis.PositionsPath);
        File.Delete(gis.MapPath);
        File.Delete(gis.PositionsPath);

        var (exit, _) = await ImportInAnotherProcess(gis.RecipePath);

        Assert.Equal(ImportProgram.Success, exit);
        Assert.Equal(map, File.ReadAllBytes(gis.MapPath));
        Assert.Equal(positions, File.ReadAllBytes(gis.PositionsPath));
        Assert.Equal(7, gis.LoadMap().Places.Count);
    }

    [Fact]
    public void WithoutARecipeTheToolPrintsItsUsage()
    {
        var (exit, output, _) = ImportFixture.Run();
        var (misusedExit, _, misusedError) = ImportFixture.Run("one.json", "two.json");

        Assert.Equal(ImportProgram.Success, exit);
        Assert.Contains("Usage: map-import <recipe.import.json>", output, StringComparison.Ordinal);
        Assert.Equal(ImportProgram.UsageError, misusedExit);
        Assert.Contains("Usage: map-import", misusedError, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("Nowhere", "no place of that name")]
    [InlineData("Twin", "2 places of that name")]
    public void APlaceMustNameExactlyOnePlaceInTheLayer(string name, string reason)
    {
        using var gis = new ImportFixture();

        var (exit, _, error) = gis.Import($$"""{ "id": "here", "name": "Here", "gis": "{{name}}", "offRoad": true }""");

        Assert.Equal(ImportProgram.ImportError, exit);
        Assert.Contains("here", error, StringComparison.Ordinal);
        Assert.Contains(reason, error, StringComparison.Ordinal);
    }
}
