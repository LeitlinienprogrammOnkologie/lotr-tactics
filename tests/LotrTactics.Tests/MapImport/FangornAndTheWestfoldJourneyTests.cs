using System.Text.Json;
using LotrTactics.Core.Calendars;
using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;
using LotrTactics.MapImport;
using LotrTactics.Tests.Scenarios;

namespace LotrTactics.Tests.MapImport;

/// <summary>
/// The Fangorn and the Westfold map's travel days are calibrated against the Westfold's dated journeys, kept as they
/// are, and two more that Appendix B dates (design §5): the Ents' march from Derndingle to Isengard, and Éomer's ride
/// home from the edge of Fangorn, which only checks routes the Westfold's journeys set. Gríma's flight to Isengard is
/// left uncalibrated, with the reason in the recipe.
/// </summary>
public class FangornAndTheWestfoldJourneyTests
{
    private const int TheEntsMarch = 4;
    private const int EomersRide = 5;

    [Fact]
    public void TheWestfoldsDatedJourneysComeFirstAndAreKeptAsTheyAre()
    {
        var westfold = Journeys(WestfoldMapTests.RecipePath);

        Assert.Equal(westfold, Journeys(FangornAndTheWestfoldMapTests.RecipePath).Take(westfold.Count));
    }

    [Theory]
    [InlineData(TheEntsMarch, "derndingle", "2 March 3019")] // the Entmoot ends in the afternoon, and the Ents march
    [InlineData(TheEntsMarch, "isengard", "2 March 3019")] // they reach Isengard that night
    [InlineData(EomersRide, "edge-of-fangorn", "30 February 3019")] // Éomer, riding home, meets Aragorn on the plains
    [InlineData(EomersRide, "edoras", "1 March 3019")] // he is back at Edoras
    public void TheJourneysHaveTheDatesOfAppendixB(int journey, string place, string date)
    {
        var stop = Assert.Single(Journeys(FangornAndTheWestfoldMapTests.RecipePath)[journey], s => s.Place == place);

        Assert.Equal(date, stop.Date);
        Assert.Contains("Appendix B", stop.Event, StringComparison.Ordinal);
    }

    [Fact]
    public void TheEntsMarchFromDerndingleByTheWesternEavesToIsengard()
    {
        Assert.Equal(
            ["derndingle", "western-eaves", "isengard"],
            Journeys(FangornAndTheWestfoldMapTests.RecipePath)[TheEntsMarch].Select(s => s.Place));
    }

    [Fact]
    public void EomersRideFromTheEdgeOfFangornIsOnARouteTheWestfoldsJourneysAlreadySet()
    {
        var westfold = MapFile.Load(WestfoldMapTests.MapPath);
        var map = MapFile.Load(FangornAndTheWestfoldMapTests.MapPath);

        Assert.Equal(
            westfold.RoutesFrom("edoras").Single(r => r.OtherEnd("edoras") == "edge-of-fangorn"),
            map.RoutesFrom("edoras").Single(r => r.OtherEnd("edoras") == "edge-of-fangorn"));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(TheEntsMarch)]
    [InlineData(EomersRide)]
    public void TravellersTakingADatedJourneyWithNoOneElseAboutArriveOnEachDate(int index)
    {
        var journey = Journeys(FangornAndTheWestfoldMapTests.RecipePath)[index];
        var scenario = TestScenario.Load(ScenarioJson(journey), JourneyMapJson(journey));

        var run = Run.Complete(scenario, seed: 1);

        var map = scenario.Map;
        var ticks = run.Chronicle.Entries.Where(e => e.Text.StartsWith("arrive ", StringComparison.Ordinal))
            .ToDictionary(e => map.Places.Single(p => p.Name == e.Text["arrive ".Length..]).Id, e => e.Tick);
        var dated = journey.Skip(1).Where(s => s.Date is not null).Select(s => (s.Place, Date: scenario.Calendar.Parse(s.Date!))).ToList();
        var wrong = dated.Where(s => !ticks.TryGetValue(s.Place, out int tick) || tick != TicksFrom(scenario, s.Date))
            .Select(s => $"{s.Place}: {scenario.Calendar.Format(s.Date)} in the books, " +
                (ticks.TryGetValue(s.Place, out int tick) ? $"tick {tick} in the run, not {TicksFrom(scenario, s.Date)}" : "never reached in the run"))
            .ToList();

        Assert.True(wrong.Count == 0, string.Join("\n", wrong));
        Assert.Equal("the-end-reached", run.EndedBy);
    }

    [Fact]
    public void GrimasFlightToIsengardIsLeftUncalibratedWithTheReason()
    {
        using var recipe = JsonDocument.Parse(File.ReadAllText(FangornAndTheWestfoldMapTests.RecipePath));
        var calibration = recipe.RootElement.GetProperty("calibration");
        var flight = Assert.Single(calibration.GetProperty("uncalibrated").EnumerateArray());
        var stops = flight.GetProperty("stops").EnumerateArray()
            .Select(s => (s.GetProperty("place").GetString(), s.GetProperty("date").GetString()))
            .ToList();
        var map = MapFile.Load(FangornAndTheWestfoldMapTests.MapPath);

        Assert.Equal([("edoras", "2 March 3019"), ("isengard", "5 March 3019")], stops);
        Assert.All(stops, s => Assert.True(map.HasPlace(s.Item1!), s.Item1));
        Assert.Contains("three days", flight.GetProperty("reason").GetString(), StringComparison.Ordinal);
        Assert.DoesNotContain(
            Journeys(FangornAndTheWestfoldMapTests.RecipePath),
            journey => journey.Any(s => s.Date == "5 March 3019" && s.Place == "isengard") && journey.Any(s => s.Date == "2 March 3019" && s.Place == "edoras"));
    }

    [FactWhenMapLayersArePresent]
    public void EveryOtherRouteGoesAtThePaceTheDatedJourneysSetForItsTerrain()
    {
        var import = MapImporter.Import(FangornAndTheWestfoldMapTests.RecipePath);
        using var positions = JsonDocument.Parse(import.PositionsJson);
        var metres = positions.RootElement.GetProperty("routes").EnumerateArray()
            .ToDictionary(r => r.GetProperty("id").GetString()!, r => r.GetProperty("lengthMetres").GetDouble());
        var map = MapFile.Load(FangornAndTheWestfoldMapTests.MapPath);
        var dated = Journeys(FangornAndTheWestfoldMapTests.RecipePath)
            .SelectMany(journey =>
            {
                int lastDate = journey.FindLastIndex(s => s.Date is not null);
                return journey.Take(lastDate).Zip(journey.Skip(1).Take(lastDate))
                    .Select(leg => map.RoutesFrom(leg.First.Place).Single(r => r.OtherEnd(leg.First.Place) == leg.Second.Place));
            })
            .Distinct()
            .ToList();
        var kmPerDay = dated.GroupBy(r => r.Terrain).ToDictionary(g => g.Key, g => g.Sum(r => metres[r.Id]) / 1000 / g.Sum(r => (double)r.TravelDays));

        Assert.Equal(["forest", "plains", "road"], kmPerDay.Keys.Order());
        Assert.Equal(map.Routes.Select(r => r.Terrain).Distinct().Order(), kmPerDay.Keys.Order());
        Assert.Contains(map.Routes.Except(dated), r => r.Terrain == "forest");
        foreach (var route in map.Routes.Except(dated))
        {
            double days = Math.Max(0.1, metres[route.Id] / 1000 / kmPerDay[route.Terrain]);
            Assert.True(Math.Abs((double)route.TravelDays - days) <= 0.1, $"{route.Id}: {route.TravelDays} days, but {days:0.00} at the {route.Terrain}'s pace");
        }
    }

    /// <summary>How many ticks after the scenario's start <paramref name="date"/> falls.</summary>
    private static int TicksFrom(Scenario scenario, CalendarDate date)
    {
        int ticks = 0;
        for (var day = scenario.Start; day < date; day = scenario.Calendar.NextDay(day))
        {
            ticks++;
        }

        return ticks;
    }

    /// <summary>
    /// A lone traveller sets out on the journey's first date from its first stop, making for its last stop. No one else
    /// is about: no factions, no anchors.
    /// </summary>
    private static string ScenarioJson(List<Stop> journey) =>
        $$"""
        {
          "name": "A dated journey",
          "calendar": "{{TestScenario.ShireCalendar}}",
          "map": "map.json",
          "start": "{{journey[0].Date}}",
          {{TestScenario.Sides}}
          "templates": { "start": "{date}: start", "departure": "leave {from}", "arrival": "arrive {place}" },
          "characters": [
            { "id": "traveller", "name": "Traveller", "goals": [ { "kind": "reachPlace", "place": "{{journey[^1].Place}}", "weight": 1 } ] }
          ],
          "companies": [ { "id": "travellers", "name": "The travellers", "members": ["traveller"], "at": "{{journey[0].Place}}" } ],
          "endConditions": [
            { "kind": "reaches", "id": "the-end-reached", "character": "traveller", "place": "{{journey[^1].Place}}", "template": "{date}: {character} reaches {place}." },
            { "kind": "date", "id": "deadline", "date": "30 March 3019", "template": "{date}: out of time." }
          ]
        }
        """;

    /// <summary>The committed map cut down to the journey's stops and the routes between them, so that the journey is the only way.</summary>
    private static string JourneyMapJson(List<Stop> journey)
    {
        var map = MapFile.Load(FangornAndTheWestfoldMapTests.MapPath);
        var routes = journey.Zip(journey.Skip(1)).Select(leg => map.RoutesFrom(leg.First.Place).Single(r => r.OtherEnd(leg.First.Place) == leg.Second.Place));
        return JsonSerializer.Serialize(new
        {
            name = "A dated journey",
            places = journey.Select(s => map.Place(s.Place)).Select(p => new { id = p.Id, name = p.Name }),
            routes = routes.Select(r => new { id = r.Id, between = new[] { r.PlaceA, r.PlaceB }, travelDays = r.TravelDays, terrain = r.Terrain, danger = r.Danger }),
        });
    }

    /// <summary>The calibrated journeys in a recipe, in order, each as its stops with their dates and events if they have them.</summary>
    private static List<List<Stop>> Journeys(string recipePath)
    {
        using var recipe = JsonDocument.Parse(File.ReadAllText(recipePath));
        return recipe.RootElement.GetProperty("calibration").GetProperty("journeys").EnumerateArray()
            .Select(journey => journey.GetProperty("stops").EnumerateArray()
                .Select(stop => new Stop(
                    stop.GetProperty("place").GetString()!,
                    stop.TryGetProperty("date", out var date) ? date.GetString() : null,
                    stop.TryGetProperty("event", out var happened) ? happened.GetString() : null))
                .ToList())
            .ToList();
    }

    private sealed record Stop(string Place, string? Date, string? Event);
}
