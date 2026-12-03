using LotrTactics.Core.Maps;
using LotrTactics.Core.Scenarios;

namespace LotrTactics.Tests.Scenarios;

/// <summary>Map data that is wrong fails to load, with a message that names the map file and says where and why.</summary>
public class MapFileTests
{
    [Theory]
    [InlineData("\"travelDays\": 1.5", "\"travelDays\": 0", "routes[1].travelDays", "more than 0")]
    [InlineData("\"travelDays\": 1.5,", "", "travelDays", "")]
    [InlineData("\"between\": [\"ashford\", \"brookend\"]", "\"between\": [\"ashford\", \"eastmoor\"]", "routes[1]", "eastmoor")]
    [InlineData("\"between\": [\"ashford\", \"brookend\"]", "\"between\": [\"ashford\"]", "routes[1].between", "exactly two")]
    [InlineData("\"between\": [\"ashford\", \"brookend\"]", "\"between\": [\"ashford\", \"ashford\"]", "routes[1]", "back to itself")]
    [InlineData("{ \"id\": \"dunmere\", \"name\": \"Dunmere\" }", "{ \"id\": \"ashford\", \"name\": \"Dunmere\" }", "places[3].id", "ashford")]
    [InlineData("\"id\": \"brookend-coldwell\"", "\"id\": \"ashford-brookend\"", "routes[2].id", "ashford-brookend")]
    [InlineData("\"terrain\": \"forest\"", "\"terrain\": \"\"", "routes[0].terrain", "")]
    [InlineData("\"danger\": 2", "\"danger\": -1", "routes[0].danger", "0 or more")]
    [InlineData("\"routes\"", "\"roads\"", "roads", "")]
    [InlineData("\"name\": \"Dunmere\"", "\"name\": \"Dunmere\", \"region\": \"fells\"", "places[3].region", "names 'fells', but the map declares no regions")]
    public void InvalidMapDataIsRejectedWithItsLocation(string valid, string invalid, string expectedLocation, string expectedReason) =>
        AssertRejected(TestScenario.TravelMap, valid, invalid, expectedLocation, expectedReason);

    [Theory]
    [InlineData("\"name\": \"Dunmere\", \"region\": \"fells\"", "\"name\": \"Dunmere\"", "places[3].region", "must be present, because the map declares regions")]
    [InlineData("\"name\": \"Dunmere\", \"region\": \"fells\"", "\"name\": \"Dunmere\", \"region\": \"moors\"", "places[3].region", "names 'moors', which is not one of the map's regions ('vale', 'fells')")]
    [InlineData("\"id\": \"fells\"", "\"id\": \"vale\"", "regions[1].id", "must be present and unique, but is 'vale'")]
    public void OnAMapWithRegionsEveryPlaceMustNameOneOfThem(string valid, string invalid, string expectedLocation, string expectedReason) =>
        AssertRejected(MapWithRegions, valid, invalid, expectedLocation, expectedReason);

    private static void AssertRejected(string map, string valid, string invalid, string expectedLocation, string expectedReason)
    {
        Assert.Contains(valid, map, StringComparison.Ordinal);

        var e = Assert.Throws<ScenarioException>(() => LoadMap(map.Replace(valid, invalid, StringComparison.Ordinal)));

        Assert.Contains("map.json", e.Message, StringComparison.Ordinal);
        Assert.Contains(expectedLocation, e.Message, StringComparison.Ordinal);
        Assert.Contains(expectedReason, e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void APlaceMayHaveADescriptionForTheViewerToShow()
    {
        string map = TestScenario.TravelMap.Replace(
            "{ \"id\": \"dunmere\", \"name\": \"Dunmere\" }",
            "{ \"id\": \"dunmere\", \"name\": \"Dunmere\", \"description\": \"A village by a still lake.\" }",
            StringComparison.Ordinal);

        var places = TestScenario.Load(TestScenario.TravelJson(walkerGoes: null), map).Map.Places;

        Assert.Equal("A village by a still lake.", places.Single(p => p.Id == "dunmere").Description);
        Assert.Null(places.Single(p => p.Id == "ashford").Description);
    }

    [Fact]
    public void AMapMayGroupItsPlacesIntoRegions()
    {
        var map = LoadMap(MapWithRegions);

        Assert.Equal([new Region("vale", "the Vale"), new Region("fells", "the High Fells")], map.Regions);
        Assert.Equal(["vale", "vale", "fells", "fells"], map.Places.Select(p => p.Region));
    }

    [Fact]
    public void AMapThatDeclaresNoRegionsHasNone()
    {
        var map = LoadMap(TestScenario.TravelMap);

        Assert.Empty(map.Regions);
        Assert.All(map.Places, p => Assert.Null(p.Region));
    }

    [Fact]
    public void AMissingMapFileIsNamed()
    {
        string json = TestScenario.TravelJson(walkerGoes: null).Replace("\"map.json\"", "\"no-such-map.json\"", StringComparison.Ordinal);

        var e = Assert.Throws<ScenarioException>(() => TestScenario.Load(json, TestScenario.TravelMap));

        Assert.Contains("no-such-map.json", e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AMapKeepsItsPlacesAndRoutesInTheOrderTheDataListsThem()
    {
        var map = TestScenario.Load(TestScenario.TravelJson(walkerGoes: null), TestScenario.TravelMap).Map;

        Assert.Equal(["Ashford", "Brookend", "Coldwell", "Dunmere"], map.Places.Select(p => p.Name));
        Assert.Equal(["ashford-dunmere", "ashford-brookend"], map.RoutesFrom("ashford").Select(r => r.Id));
        var route = map.Route("ashford-brookend");
        Assert.Equal((1.5m, "road", 0.0), (route.TravelDays, route.Terrain, route.Danger));
    }

    /// <summary>The travel map with Ashford and Brookend in the Vale, and Coldwell and Dunmere in the High Fells.</summary>
    private const string MapWithRegions =
        """
        {
          "name": "Test map",
          "regions": [
            { "id": "vale", "name": "the Vale" },
            { "id": "fells", "name": "the High Fells" }
          ],
          "places": [
            { "id": "ashford", "name": "Ashford", "region": "vale" },
            { "id": "brookend", "name": "Brookend", "region": "vale" },
            { "id": "coldwell", "name": "Coldwell", "region": "fells" },
            { "id": "dunmere", "name": "Dunmere", "region": "fells" }
          ],
          "routes": [
            { "id": "ashford-brookend", "between": ["ashford", "brookend"], "travelDays": 1.5, "terrain": "road", "danger": 0 }
          ]
        }
        """;

    private static Map LoadMap(string map) => TestScenario.Load(TestScenario.TravelJson(walkerGoes: null), map).Map;
}
