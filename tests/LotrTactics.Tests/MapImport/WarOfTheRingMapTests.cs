using System.Globalization;
using System.Text.Json;
using LotrTactics.Core.Maps;
using LotrTactics.Core.Scenarios;
using LotrTactics.MapImport;
using LotrTactics.Tests.Build;

namespace LotrTactics.Tests.MapImport;

/// <summary>
/// The War of the Ring's map, data/maps/war-of-the-ring.json, imported from ME-GIS by the recipe beside it from the
/// place list the user reviewed (docs/war-of-the-ring/places.md; spec, "The map"; design §5). These tests read only
/// committed files, so they pass on a fresh clone without the ME-GIS layers, except those marked as needing them.
/// </summary>
public class WarOfTheRingMapTests
{
    public static string MapPath { get; } = RepoPaths.At("data", "maps", "war-of-the-ring.json");

    public static string RecipePath { get; } = RepoPaths.At("data", "maps", "war-of-the-ring.import.json");

    internal static Map WarOfTheRing { get; } = MapFile.Load(MapPath);

    [Fact]
    public void TheMapHasTheReviewedPlacesInTheirRegionsWithHaradUmbarAndRhunAsItsEdgePlaces()
    {
        Assert.Equal(PlaceList.Regions.Select(r => new Region(r.Id, r.Name)), WarOfTheRing.Regions);
        Assert.Equal(
            PlaceList.Places.Select(p => (p.Id, p.Name, p.Region, p.Edge)),
            WarOfTheRing.Places.Select(p => (p.Id, p.Name, p.Region!, p.Edge)));
        Assert.Equal(["harad", "umbar", "rhun"], WarOfTheRing.Places.Where(p => p.Edge).Select(p => p.Id));
        Assert.Equal((142, 32), (WarOfTheRing.Places.Count, WarOfTheRing.Regions.Count));
    }

    [Fact]
    public void TheMapHasTheReviewedRoutesEachNamedForItsEndsInTheOrderGiven()
    {
        Assert.Equal(
            PlaceList.Routes.Select(r => ($"{r.From}-{r.To}", r.From, r.To, r.Terrain, (double)r.Danger)),
            WarOfTheRing.Routes.Select(r => (r.Id, r.PlaceA, r.PlaceB, r.Terrain, r.Danger)));
        Assert.Equal(218, WarOfTheRing.Routes.Count);
    }

    [Fact]
    public void TheRecipeTakesEachPlaceFromTheLayerOrAddsItByHandAsTheReviewedListSays()
    {
        var recipe = RecipePlaces().ToDictionary(p => p.GetProperty("id").GetString()!);

        Assert.Equal(PlaceList.Places.Select(p => p.Id), recipe.Keys);
        Assert.All(PlaceList.Places, listed => Assert.Equal(listed.Placed, Placed(recipe[listed.Id])));
    }

    [Fact]
    public void TheRecipeTakesEachRouteByRoadOrStraightAcrossCountryAsTheReviewedListSays()
    {
        using var recipe = JsonDocument.Parse(File.ReadAllText(RecipePath));
        var ways = recipe.RootElement.GetProperty("routes").EnumerateArray()
            .Select(r => r.GetProperty("way").GetString() == "crossCountry" ? "straight" : r.GetProperty("way").GetString());

        Assert.Equal(PlaceList.Routes.Select(r => r.Way), ways);
    }

    [Fact]
    public void EveryPlaceCanReachEveryOtherEdgePlacesIncluded()
    {
        var all = WarOfTheRing.Places.Select(p => p.Id).Order(StringComparer.Ordinal).ToList();

        Assert.All(WarOfTheRing.Places, p => Assert.Equal(all, WarOfTheRing.TravelDaysTo(p.Id).Keys.Order(StringComparer.Ordinal)));
    }

    [Fact]
    public void EveryPlaceHasADescriptionOfItsOwnForTheViewer()
    {
        Assert.All(WarOfTheRing.Places, p => Assert.False(string.IsNullOrWhiteSpace(p.Description), p.Id));
        Assert.Equal(WarOfTheRing.Places.Count, WarOfTheRing.Places.Select(p => p.Description).Distinct().Count());
    }

    [Fact]
    public void TheRoadSlicesPlacesAndRoutesAreAllHereAsTheyAre()
    {
        var road = MapFile.Load(MilestoneMapTests.MapPath);

        Assert.All(road.Places, p => Assert.Equal((p.Id, p.Name), (WarOfTheRing.Place(p.Id).Id, WarOfTheRing.Place(p.Id).Name)));
        Assert.All(road.Routes, r => Assert.Contains(r, WarOfTheRing.Routes));
    }

    /// <summary>
    /// Riders and walkers can't share a pace, since a route takes everyone the same days, so the later slices' roads
    /// are a highway here and Fangorn's paths an Ents' wood (the place list's first question). Their days stay.
    /// </summary>
    [Fact]
    public void TheLaterSlicesPlacesAndRoutesAreAllHereWithTheirRoadsAHighwayAndTheirForestAnEntwood()
    {
        var fangorn = MapFile.Load(FangornAndTheWestfoldMapTests.MapPath);
        var renamed = new Dictionary<string, string> { ["road"] = "highway", ["forest"] = "entwood", ["plains"] = "plains" };

        Assert.All(fangorn.Places, p => Assert.Equal((p.Id, p.Name), (WarOfTheRing.Place(p.Id).Id, WarOfTheRing.Place(p.Id).Name)));
        Assert.All(fangorn.Routes, r => Assert.Contains(r with { Terrain = renamed[r.Terrain] }, WarOfTheRing.Routes));
    }

    [Fact]
    public void PositionsAreWrittenOnlyToAFolderThatGitIgnores()
    {
        using var recipe = JsonDocument.Parse(File.ReadAllText(RecipePath));
        string positions = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(RecipePath)!, recipe.RootElement.GetProperty("positions").GetString()!));
        string gis = RepoPaths.At("data", "gis") + Path.DirectorySeparatorChar;

        Assert.StartsWith(gis, positions, StringComparison.Ordinal);
        Assert.Contains(Path.DirectorySeparatorChar, positions[gis.Length..]);
        Assert.Contains("data/gis/*/", File.ReadAllLines(RepoPaths.At(".gitignore")));
    }

    [Fact]
    public void TheCommittedMapAndRecipeHoldNoCoordinates()
    {
        foreach (string path in new[] { MapPath, RecipePath })
        {
            string json = File.ReadAllText(path);

            Assert.DoesNotContain("\"at\"", json, StringComparison.Ordinal);
            Assert.DoesNotContain("\"line\"", json, StringComparison.Ordinal);
            Assert.DoesNotContain("Metres\"", json.Replace("maxSnapMetres\"", "").Replace("joinMetres\"", ""), StringComparison.Ordinal);
        }
    }

    [FactWhenMapLayersArePresent]
    public void TheCommittedMapHoldsNoNumberFromThePositionsFile()
    {
        var import = MapImporter.Import(RecipePath);
        using var positions = JsonDocument.Parse(import.PositionsJson);
        var coordinates = Numbers(positions.RootElement).Where(n => Math.Abs(n) >= 1000).Select(n => n.ToString(CultureInfo.InvariantCulture)).ToHashSet();
        string committed = File.ReadAllText(MapPath) + File.ReadAllText(RecipePath);

        Assert.NotEmpty(coordinates);
        Assert.DoesNotContain(coordinates, c => committed.Contains(c, StringComparison.Ordinal));
    }

    [FactWhenMapLayersArePresent]
    public void TheCommittedMapIsWhatTheRecipeImportsFromTheLayers()
    {
        var result = MapImporter.Import(RecipePath);

        Assert.Equal(Path.GetFullPath(MapPath), result.MapPath);
        Assert.Equal(File.ReadAllText(MapPath).ReplaceLineEndings("\n"), result.MapJson);
    }

    /// <summary>How the recipe places a place, written as the reviewed list writes it.</summary>
    private static string Placed(JsonElement place)
    {
        if (place.TryGetProperty("gis", out var gis))
        {
            string name = $"`{gis.GetString()}`" + (gis.GetString() == "Carach Angren" ? "†" : "");
            return place.TryGetProperty("offRoad", out var offRoad) && offRoad.GetBoolean() ? $"{name}, off the road" : name;
        }

        if (place.TryGetProperty("crossing", out var crossing))
        {
            var road = crossing.GetProperty("road");
            return $"by hand: where the road `{road[0].GetString()}` to `{road[1].GetString()}` crosses the {crossing.GetProperty("river").GetString()}";
        }

        var along = place.GetProperty("along");
        bool byRoad = along.TryGetProperty("road", out var way);
        if (!byRoad)
        {
            way = along.GetProperty("crossCountry");
        }

        string fraction = along.GetProperty("fraction").GetDouble().ToString(CultureInfo.InvariantCulture);
        return $"by hand: {fraction} along the {(byRoad ? "road" : "straight way")} `{way[0].GetString()}` to `{way[1].GetString()}`";
    }

    private static IEnumerable<double> Numbers(JsonElement element) => element.ValueKind switch
    {
        JsonValueKind.Number => [element.GetDouble()],
        JsonValueKind.Array => element.EnumerateArray().SelectMany(Numbers),
        JsonValueKind.Object => element.EnumerateObject().SelectMany(p => Numbers(p.Value)),
        _ => [],
    };

    private static List<JsonElement> RecipePlaces()
    {
        using var recipe = JsonDocument.Parse(File.ReadAllText(RecipePath));
        return recipe.RootElement.GetProperty("places").EnumerateArray().Select(p => p.Clone()).ToList();
    }
}
