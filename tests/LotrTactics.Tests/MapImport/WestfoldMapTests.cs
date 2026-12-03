using System.Text.Json;
using LotrTactics.Core.Maps;
using LotrTactics.Core.Scenarios;
using LotrTactics.MapImport;
using LotrTactics.Tests.Build;

namespace LotrTactics.Tests.MapImport;

/// <summary>
/// The milestone-2 map, tests/LotrTactics.Tests/Fixtures/helms-deep/maps/westfold.json, imported from ME-GIS by the recipe beside it. These tests read only
/// committed files, so they pass on a fresh clone without the ME-GIS layers, except the one marked as needing them.
/// </summary>
public class WestfoldMapTests
{
    public static string MapPath { get; } = RepoPaths.Fixture("helms-deep", "maps", "westfold.json");

    public static string RecipePath { get; } = RepoPaths.Fixture("helms-deep", "maps", "westfold.import.json");

    private static Map Westfold => MapFile.Load(MapPath);

    [Fact]
    public void EveryPlaceHasADescriptionForTheViewer()
    {
        Assert.All(Westfold.Places, p => Assert.False(string.IsNullOrWhiteSpace(p.Description), p.Id));
    }

    [Fact]
    public void TheMapHasTheWestfoldsPlacesAndEveryOneCanReachEveryOther()
    {
        var map = Westfold;

        Assert.InRange(map.Places.Count, 9, 15);
        Assert.All(
            ["edoras", "fords-of-isen", "isengard", "edge-of-fangorn", "helms-dike", "helms-deep", "hornburg"],
            place => Assert.True(map.HasPlace(place), $"The map has no place '{place}'."));
        Assert.Equal(map.Places.Select(p => p.Id).Order(StringComparer.Ordinal), map.TravelDaysTo("hornburg").Keys.Order(StringComparer.Ordinal));
    }

    [Theory]
    [InlineData("westfold")]
    [InlineData("helms-dike")]
    [InlineData("hornburg")]
    public void PlacesTheLayerLacksAreAddedByHandOnTheRoads(string place)
    {
        var recipePlace = RecipePlaces().Single(p => p.GetProperty("id").GetString() == place);

        Assert.True(recipePlace.TryGetProperty("along", out _));
        Assert.True(Westfold.HasPlace(place));
    }

    [Theory]
    [InlineData("hornburg")]
    [InlineData("helms-deep")]
    public void FromTheFordsAndFromEdorasTheWayToTheHornburgAndTheDeepIsOverHelmsDike(string place)
    {
        var map = Westfold;
        var withoutTheDike = new Map(
            "without Helm's Dike",
            map.Places.Where(p => p.Id != "helms-dike").ToList(),
            map.Routes.Where(r => !r.Joins("helms-dike")).ToList());

        Assert.Contains("fords-of-isen", map.TravelDaysTo(place).Keys);
        Assert.Contains("edoras", map.TravelDaysTo(place).Keys);
        Assert.DoesNotContain("fords-of-isen", withoutTheDike.TravelDaysTo(place).Keys);
        Assert.DoesNotContain("edoras", withoutTheDike.TravelDaysTo(place).Keys);
    }

    [Fact]
    public void TheRoadFromIsengardToTheWestfoldCrossesTheFordsOfIsen()
    {
        var map = Westfold;
        var withoutTheFords = new Map(
            "without the Fords of Isen",
            map.Places.Where(p => p.Id != "fords-of-isen").ToList(),
            map.Routes.Where(r => !r.Joins("fords-of-isen")).ToList());
        var roadsOnly = new Map("roads only", withoutTheFords.Places, withoutTheFords.Routes.Where(r => r.Terrain == "road").ToList());

        Assert.DoesNotContain("isengard", roadsOnly.TravelDaysTo("westfold").Keys);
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
    public void TheCommittedMapIsWhatTheRecipeImportsFromTheLayers()
    {
        var result = MapImporter.Import(RecipePath);

        Assert.Equal(Path.GetFullPath(MapPath), result.MapPath);
        Assert.Equal(File.ReadAllText(MapPath).ReplaceLineEndings("\n"), result.MapJson);
    }

    private static List<JsonElement> RecipePlaces()
    {
        using var recipe = JsonDocument.Parse(File.ReadAllText(RecipePath));
        return recipe.RootElement.GetProperty("places").EnumerateArray().Select(p => p.Clone()).ToList();
    }
}
