using System.Text.Json;
using LotrTactics.Core.Maps;
using LotrTactics.Core.Scenarios;
using LotrTactics.MapImport;
using LotrTactics.Tests.Build;
using LotrTactics.Tests.GoldenRuns;

namespace LotrTactics.Tests.MapImport;

/// <summary>
/// The milestone-1 map, tests/LotrTactics.Tests/Fixtures/road-to-rivendell/maps/road-to-rivendell.json, imported from ME-GIS by the recipe beside it. These tests
/// read only committed files, so they pass on a fresh clone without the ME-GIS layers.
/// </summary>
public class MilestoneMapTests
{
    public static string MapPath { get; } = RepoPaths.Fixture("road-to-rivendell", "maps", "road-to-rivendell.json");

    public static string RecipePath { get; } = RepoPaths.Fixture("road-to-rivendell", "maps", "road-to-rivendell.import.json");

    private static Map MilestoneMap => MapFile.Load(MapPath);

    [Fact]
    public void TheScenarioTravelsOnTheImportedMap()
    {
        var scenario = ScenarioFile.Load(RoadToRivendellTests.ScenarioPath);

        Assert.Equal(MilestoneMap.Places, scenario.Map.Places);
        Assert.Equal(MilestoneMap.Routes, scenario.Map.Routes);
    }

    [Fact]
    public void EveryPlaceHasADescriptionForTheViewer()
    {
        Assert.All(MilestoneMap.Places, p => Assert.False(string.IsNullOrWhiteSpace(p.Description), p.Id));
    }

    [Fact]
    public void TheMapHasFifteenToTwentyPlacesAndEveryOneCanReachRivendellFromHobbiton()
    {
        var map = MilestoneMap;

        Assert.InRange(map.Places.Count, 15, 20);
        Assert.Equal(map.Places.Select(p => p.Id).Order(StringComparer.Ordinal), map.TravelDaysTo("hobbiton").Keys.Order(StringComparer.Ordinal));
        Assert.True(map.HasPlace("rivendell"));
    }

    [Fact]
    public void RivendellCanBeReachedFromHobbitonAlongTheGreatRoad()
    {
        var roadOnly = new Map("road only", MilestoneMap.Places, MilestoneMap.Routes.Where(r => r.Terrain == "road").ToList());

        Assert.Contains("hobbiton", roadOnly.TravelDaysTo("rivendell").Keys);
    }

    [Theory]
    [InlineData("crickhollow", "along")]
    [InlineData("brandywine-bridge", "crossing")]
    [InlineData("bucklebury-ferry", "crossing")]
    [InlineData("last-bridge", "crossing")]
    [InlineData("ford-of-bruinen", "crossing")]
    public void PlacesTheLayerLacksAreAddedByHandOnTheRoads(string place, string how)
    {
        var recipePlace = RecipePlaces().Single(p => p.GetProperty("id").GetString() == place);

        Assert.True(recipePlace.TryGetProperty(how, out _));
        Assert.True(MilestoneMap.HasPlace(place));
    }

    [Theory]
    [InlineData("woodhall", "bucklebury-ferry")] // the short cut to the ferry
    [InlineData("crickhollow", "old-forest")] // through the Old Forest
    [InlineData("old-forest", "barrow-downs")] // and over the Barrow-downs
    [InlineData("barrow-downs", "bree")]
    [InlineData("bree", "midgewater-marshes")] // from Bree past the marshes
    [InlineData("midgewater-marshes", "weathertop")] // towards Weathertop
    [InlineData("last-bridge", "trollshaws")]
    [InlineData("trollshaws", "ford-of-bruinen")]
    public void TheWaysOffTheMainRoadThatTheBooksNeedAreRoutes(string from, string to)
    {
        var route = Assert.Single(MilestoneMap.RoutesFrom(from), r => r.OtherEnd(from) == to);

        Assert.NotEqual("road", route.Terrain);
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

/// <summary>A fact that needs the ME-GIS layers, which are not in git. Without them it is skipped, saying how to fetch them.</summary>
public sealed class FactWhenMapLayersArePresentAttribute : FactAttribute
{
    public FactWhenMapLayersArePresentAttribute()
    {
        if (!File.Exists(RepoPaths.At("data", "gis", "me-gis", "Roads.shp")))
        {
            Skip = $"The ME-GIS layers are not in data/gis/me-gis. {MapImporter.FetchHint}";
        }
    }
}
