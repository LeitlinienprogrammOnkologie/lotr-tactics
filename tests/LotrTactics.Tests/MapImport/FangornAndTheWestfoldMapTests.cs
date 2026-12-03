using System.Text.Json;
using LotrTactics.Core.Maps;
using LotrTactics.Core.Scenarios;
using LotrTactics.MapImport;
using LotrTactics.Tests.Build;

namespace LotrTactics.Tests.MapImport;

/// <summary>
/// The milestone-3 map, tests/LotrTactics.Tests/Fixtures/rohan-and-the-ents/maps/fangorn-and-the-westfold.json, imported from ME-GIS by the recipe beside it. It is
/// the Westfold with the heart of Fangorn joined to it. These tests read only committed files, so they pass on a fresh
/// clone without the ME-GIS layers, except the one marked as needing them.
/// </summary>
public class FangornAndTheWestfoldMapTests
{
    public static string MapPath { get; } = RepoPaths.Fixture("rohan-and-the-ents", "maps", "fangorn-and-the-westfold.json");

    public static string RecipePath { get; } = RepoPaths.Fixture("rohan-and-the-ents", "maps", "fangorn-and-the-westfold.import.json");

    private static Map FangornAndTheWestfold => MapFile.Load(MapPath);

    private static Map Westfold => MapFile.Load(WestfoldMapTests.MapPath);

    [Fact]
    public void EveryPlaceHasADescriptionForTheViewer()
    {
        Assert.All(FangornAndTheWestfold.Places, p => Assert.False(string.IsNullOrWhiteSpace(p.Description), p.Id));
    }

    [Fact]
    public void TheMapHasTheWestfoldsNinePlacesWithDerndingleAndTheWesternEavesAndEveryOneCanReachEveryOther()
    {
        var map = FangornAndTheWestfold;

        Assert.Equal(
            [.. Westfold.Places.Select(p => (p.Id, p.Name)), ("derndingle", "Derndingle"), ("western-eaves", "Western Eaves of Fangorn")],
            map.Places.Select(p => (p.Id, p.Name)));
        Assert.Equal(map.Places.Select(p => p.Id).Order(StringComparer.Ordinal), map.TravelDaysTo("derndingle").Keys.Order(StringComparer.Ordinal));
    }

    [Fact]
    public void EveryWestfoldRouteIsRepeatedWithItsIdTravelDaysTerrainAndDanger()
    {
        var routes = FangornAndTheWestfold.Routes;

        Assert.All(Westfold.Routes, route => Assert.Contains(route, routes));
    }

    [Fact]
    public void DerndingleComesFromThePlaceLayerAndTheWesternEavesAreAddedByHandOnTheWayFromDerndingleToIsengard()
    {
        var derndingle = RecipePlaces().Single(p => p.GetProperty("id").GetString() == "derndingle");
        var eaves = RecipePlaces().Single(p => p.GetProperty("id").GetString() == "western-eaves");

        Assert.Equal("Derndingle", derndingle.GetProperty("gis").GetString());
        Assert.Equal(
            ["derndingle", "isengard"],
            eaves.GetProperty("along").GetProperty("crossCountry").EnumerateArray().Select(p => p.GetString()));
    }

    [Theory]
    [InlineData("edge-of-fangorn", "derndingle")]
    [InlineData("derndingle", "western-eaves")]
    [InlineData("western-eaves", "isengard")]
    public void ForestRoutesJoinTheEdgeOfFangornDerndingleTheWesternEavesAndIsengard(string from, string to)
    {
        var route = Assert.Single(FangornAndTheWestfold.RoutesFrom(from), r => r.OtherEnd(from) == to);

        Assert.Equal("forest", route.Terrain);
    }

    [Fact]
    public void TheOnlyNewRoutesAreThroughTheForest()
    {
        var added = FangornAndTheWestfold.Routes.Except(Westfold.Routes).ToList();

        Assert.Equal(3, added.Count);
        Assert.All(added, r => Assert.Equal("forest", r.Terrain));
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
