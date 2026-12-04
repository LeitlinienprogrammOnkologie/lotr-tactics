using System.Text.Json;
using LotrTactics.Core.Calendars;
using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;
using LotrTactics.MapImport;
using LotrTactics.Tests.Scenarios;

namespace LotrTactics.Tests.MapImport;

/// <summary>
/// The War of the Ring's travel days are calibrated against the dated journeys of the reviewed place list, in its
/// order (design §5): the slices' seven first, as they are, so that their routes keep their days, then the Company's
/// to Lórien and down the Anduin, the hunters', the Rohirrim's ride to the Pelennor, the Host of the West's, Frodo and
/// Sam's to Cirith Ungol and on to Sammath Naur, Faramir's, Théoden's by the mountains, the Grey Company's and the
/// captured fleet's. Journeys that would mislead the calibration are left uncalibrated, with the reason.
/// </summary>
public class WarOfTheRingJourneyTests
{
    private static Calendar Shire { get; } = CalendarFile.Load(TestScenario.ShireCalendar);

    public static TheoryData<int> EachJourney { get; } = [.. Enumerable.Range(0, 19)];

    [Fact]
    public void TheJourneysAreTheReviewedOnesInTheirOrder()
    {
        Assert.Equal(PlaceList.Journeys, Journeys(WarOfTheRingMapTests.RecipePath).Select(j => j.Select(s => (s.Place, s.Date))));
    }

    [Fact]
    public void TheSlicesJourneysComeFirstAndAreKeptAsTheyAre()
    {
        var slices = JourneysJson(MilestoneMapTests.RecipePath).Concat(JourneysJson(FangornAndTheWestfoldMapTests.RecipePath)).Select(Compact).ToList();

        Assert.Equal(7, slices.Count);
        Assert.Equal(slices, JourneysJson(WarOfTheRingMapTests.RecipePath).Take(slices.Count).Select(Compact));
    }

    [Fact]
    public void EveryDatedStopSaysWhatHappenedThere()
    {
        Assert.All(Journeys(WarOfTheRingMapTests.RecipePath).SelectMany(j => j).Where(s => s.Date is not null),
            stop => Assert.False(string.IsNullOrWhiteSpace(stop.Event), $"{stop.Place} on {stop.Date}"));
    }

    [Theory]
    [MemberData(nameof(EachJourney))]
    public void TravellersTakingADatedJourneyWithNoOneElseAboutArriveOnEachDate(int index)
    {
        var journey = Journeys(WarOfTheRingMapTests.RecipePath)[index];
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
    public void TheJourneysLeftUncalibratedAreTheReviewedOnesWithTheJourneysAfterTheWarGivenOneByOne()
    {
        var uncalibrated = Uncalibrated();
        var listed = PlaceList.Uncalibrated.Where(u => u.Stops.Count > 0).ToList();
        var endOfTheWar = Shire.Parse("25 March 3019");

        Assert.Equal(listed.Select(u => u.Stops), uncalibrated.Take(listed.Count).Select(u => u.Stops.Select(s => (s.Place, s.Date))));
        Assert.Equal(["The journeys after the war"], PlaceList.Uncalibrated.Where(u => u.Stops.Count == 0).Select(u => u.Who));
        Assert.Equal(3, uncalibrated.Count - listed.Count);
        Assert.All(uncalibrated.Skip(listed.Count), u => Assert.True(Shire.Parse(u.Stops[0].Date!) > endOfTheWar, u.Travellers));
    }

    [Fact]
    public void EveryJourneyLeftUncalibratedSaysWhyAndStopsOnlyAtPlacesOfTheMap()
    {
        Assert.All(Uncalibrated(), u =>
        {
            Assert.False(string.IsNullOrWhiteSpace(u.Reason), u.Travellers);
            Assert.All(u.Stops, s => Assert.True(WarOfTheRingMapTests.WarOfTheRing.HasPlace(s.Place), s.Place));
            Assert.All(u.Stops.Where(s => s.Date is not null), s => Shire.Parse(s.Date!));
        });
    }

    [Fact]
    public void GrimasFlightIsLeftUncalibratedAsTheFangornSliceLeavesIt()
    {
        using var fangorn = JsonDocument.Parse(File.ReadAllText(FangornAndTheWestfoldMapTests.RecipePath));
        using var recipe = JsonDocument.Parse(File.ReadAllText(WarOfTheRingMapTests.RecipePath));

        Assert.Equal(
            Compact(fangorn.RootElement.GetProperty("calibration").GetProperty("uncalibrated")[0]),
            Compact(recipe.RootElement.GetProperty("calibration").GetProperty("uncalibrated")[0]));
    }

    [FactWhenMapLayersArePresent]
    public void EveryOtherRouteGoesAtThePaceTheDatedJourneysSetForItsTerrainAndTheSeaAtSixtyKilometresADay()
    {
        var import = MapImporter.Import(WarOfTheRingMapTests.RecipePath);
        using var positions = JsonDocument.Parse(import.PositionsJson);
        var metres = positions.RootElement.GetProperty("routes").EnumerateArray()
            .ToDictionary(r => r.GetProperty("id").GetString()!, r => r.GetProperty("lengthMetres").GetDouble());
        var map = WarOfTheRingMapTests.WarOfTheRing;
        var dated = Journeys(WarOfTheRingMapTests.RecipePath)
            .SelectMany(journey =>
            {
                int lastDate = journey.FindLastIndex(s => s.Date is not null);
                return journey.Take(lastDate).Zip(journey.Skip(1).Take(lastDate))
                    .Select(leg => map.RoutesFrom(leg.First.Place).Single(r => r.OtherEnd(leg.First.Place) == leg.Second.Place));
            })
            .Distinct()
            .ToList();
        var kmPerDay = dated.GroupBy(r => r.Terrain).ToDictionary(g => g.Key, g => g.Sum(r => metres[r.Id]) / 1000 / g.Sum(r => (double)r.TravelDays));
        kmPerDay.Add("sea", 60);

        Assert.Equal(map.Routes.Select(r => r.Terrain).Distinct().Order(), kmPerDay.Keys.Order());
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
        var map = WarOfTheRingMapTests.WarOfTheRing;
        var routes = journey.Zip(journey.Skip(1)).Select(leg => map.RoutesFrom(leg.First.Place).Single(r => r.OtherEnd(leg.First.Place) == leg.Second.Place));
        return JsonSerializer.Serialize(new
        {
            name = "A dated journey",
            places = journey.Select(s => map.Place(s.Place)).Select(p => new { id = p.Id, name = p.Name }),
            routes = routes.Select(r => new { id = r.Id, between = new[] { r.PlaceA, r.PlaceB }, travelDays = r.TravelDays, terrain = r.Terrain, danger = r.Danger }),
        });
    }

    /// <summary>The calibrated journeys in a recipe, in order, each as its stops with their dates and events if they have them.</summary>
    private static List<List<Stop>> Journeys(string recipePath) => JourneysJson(recipePath).Select(Stops).ToList();

    /// <summary>The calibrated journeys in a recipe, in order, each as its JSON.</summary>
    private static List<JsonElement> JourneysJson(string recipePath)
    {
        using var recipe = JsonDocument.Parse(File.ReadAllText(recipePath));
        return recipe.RootElement.GetProperty("calibration").GetProperty("journeys").EnumerateArray().Select(j => j.Clone()).ToList();
    }

    /// <summary>The JSON written again without the file's own layout, so that only what it says is compared.</summary>
    private static string Compact(JsonElement element) => JsonSerializer.Serialize(element);

    private static List<(string Travellers, List<Stop> Stops, string Reason)> Uncalibrated()
    {
        using var recipe = JsonDocument.Parse(File.ReadAllText(WarOfTheRingMapTests.RecipePath));
        return recipe.RootElement.GetProperty("calibration").GetProperty("uncalibrated").EnumerateArray()
            .Select(u => (u.GetProperty("travellers").GetString()!, Stops(u), u.GetProperty("reason").GetString()!))
            .ToList();
    }

    private static List<Stop> Stops(JsonElement journey) =>
        journey.GetProperty("stops").EnumerateArray()
            .Select(stop => new Stop(
                stop.GetProperty("place").GetString()!,
                stop.TryGetProperty("date", out var date) ? date.GetString() : null,
                stop.TryGetProperty("event", out var happened) ? happened.GetString() : null))
            .ToList();

    private sealed record Stop(string Place, string? Date, string? Event);
}
