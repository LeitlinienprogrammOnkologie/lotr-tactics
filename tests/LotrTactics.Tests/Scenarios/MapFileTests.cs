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
    public void InvalidMapDataIsRejectedWithItsLocation(string valid, string invalid, string expectedLocation, string expectedReason)
    {
        Assert.Contains(valid, TestScenario.TravelMap, StringComparison.Ordinal);
        string map = TestScenario.TravelMap.Replace(valid, invalid, StringComparison.Ordinal);

        var e = Assert.Throws<ScenarioException>(() => TestScenario.Load(TestScenario.TravelJson(walkerGoes: null), map));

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
}
