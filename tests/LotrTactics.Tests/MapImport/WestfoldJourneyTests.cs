using System.Text.Json;
using LotrTactics.Core.Calendars;
using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;
using LotrTactics.MapImport;
using LotrTactics.Tests.Scenarios;

namespace LotrTactics.Tests.MapImport;

/// <summary>
/// The Westfold map's travel days are calibrated against journeys that Appendix B dates (design §5): the road from
/// the edge of Fangorn to Edoras, Isengard's army marching by the Fords of Isen to the Hornburg, Théoden's riders setting
/// out from Edoras for the Hornburg on the day the scenario starts, and Théoden's ride from the Hornburg to Isengard. The
/// dated journeys are part of the import recipe beside the map.
/// </summary>
public class WestfoldJourneyTests
{
    private const int FromFangornToEdoras = 0;
    private const int IsengardsArmy = 1;
    private const int TheodenFromEdoras = 2;
    private const int TheodenToIsengard = 3;

    [Theory]
    [InlineData(FromFangornToEdoras, "edge-of-fangorn", "1 March 3019")] // Aragorn meets Gandalf; they set out for Edoras
    [InlineData(FromFangornToEdoras, "edoras", "2 March 3019")] // Théoden is healed
    [InlineData(TheodenFromEdoras, "edoras", "2 March 3019")] // the Rohirrim ride west
    [InlineData(TheodenFromEdoras, "hornburg", "3 March 3019")] // Théoden retreats to Helm's Deep; the battle begins
    [InlineData(IsengardsArmy, "isengard", "2 March 3019")] // Isengard's army marches out as the Ents come
    [InlineData(IsengardsArmy, "hornburg", "3 March 3019")] // the battle of the Hornburg begins
    [InlineData(TheodenToIsengard, "hornburg", "4 March 3019")] // Théoden and Gandalf set out for Isengard
    [InlineData(TheodenToIsengard, "isengard", "5 March 3019")] // Théoden reaches Isengard at noon
    public void TheJourneysHaveTheDatesOfAppendixB(int journey, string place, string date)
    {
        Assert.Contains((place, date), Journeys()[journey]);
    }

    [Fact]
    public void IsengardsArmyMarchesByTheFordsOfIsen()
    {
        Assert.Contains(Journeys()[IsengardsArmy], stop => stop.Place == "fords-of-isen");
    }

    [Fact]
    public void TheodensRideFromEdorasIsDatedFromTheDayItSetsOutNotFromTheRideThatBroughtGandalfThere()
    {
        var map = MapFile.Load(WestfoldMapTests.MapPath);
        var ride = Journeys()[TheodenFromEdoras];
        decimal days = ride.Zip(ride.Skip(1)).Sum(leg => map.RoutesFrom(leg.First.Place).Single(r => r.OtherEnd(leg.First.Place) == leg.Second.Place).TravelDays);

        Assert.Equal(("edoras", "2 March 3019"), ride[0]);
        Assert.Equal(2m, days); // from the start of 2 March to the end of 3 March
    }

    [Theory]
    [InlineData(FromFangornToEdoras)]
    [InlineData(IsengardsArmy)]
    [InlineData(TheodenFromEdoras)]
    [InlineData(TheodenToIsengard)]
    public void TravellersTakingADatedJourneyWithNoOneElseAboutArriveOnEachDate(int index)
    {
        var journey = Journeys()[index];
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

    [FactWhenMapLayersArePresent]
    public void EveryOtherRouteGoesAtThePaceTheDatedJourneysSetForItsTerrain()
    {
        var import = MapImporter.Import(WestfoldMapTests.RecipePath);
        using var positions = JsonDocument.Parse(import.PositionsJson);
        var metres = positions.RootElement.GetProperty("routes").EnumerateArray()
            .ToDictionary(r => r.GetProperty("id").GetString()!, r => r.GetProperty("lengthMetres").GetDouble());
        var map = MapFile.Load(WestfoldMapTests.MapPath);
        var dated = Journeys()
            .SelectMany(journey =>
            {
                int lastDate = journey.FindLastIndex(s => s.Date is not null);
                return journey.Take(lastDate).Zip(journey.Skip(1).Take(lastDate))
                    .Select(leg => map.RoutesFrom(leg.First.Place).Single(r => r.OtherEnd(leg.First.Place) == leg.Second.Place));
            })
            .Distinct()
            .ToList();
        var kmPerDay = dated.GroupBy(r => r.Terrain).ToDictionary(g => g.Key, g => g.Sum(r => metres[r.Id]) / 1000 / g.Sum(r => (double)r.TravelDays));

        Assert.Equal(map.Routes.Select(r => r.Terrain).Distinct().Order(), kmPerDay.Keys.Order());
        Assert.NotEmpty(map.Routes.Except(dated));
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
    /// A lone rider sets out on the journey's first date from its first stop, making for its last stop. No one else is
    /// about: no factions, no anchors.
    /// </summary>
    private static string ScenarioJson(List<(string Place, string? Date)> journey) =>
        $$"""
        {
          "name": "A dated journey",
          "calendar": "{{TestScenario.ShireCalendar}}",
          "map": "map.json",
          "start": "{{journey[0].Date}}",
          {{TestScenario.Sides}}
          "templates": { "start": "{date}: start", "departure": "leave {from}", "arrival": "arrive {place}" },
          "characters": [
            { "id": "rider", "name": "Rider", "goals": [ { "kind": "reachPlace", "place": "{{journey[^1].Place}}", "weight": 1 } ] }
          ],
          "companies": [ { "id": "riders", "name": "The riders", "members": ["rider"], "at": "{{journey[0].Place}}" } ],
          "endConditions": [
            { "kind": "reaches", "id": "the-end-reached", "character": "rider", "place": "{{journey[^1].Place}}", "template": "{date}: {character} reaches {place}." },
            { "kind": "date", "id": "deadline", "date": "30 March 3019", "template": "{date}: out of time." }
          ]
        }
        """;

    /// <summary>The committed Westfold map cut down to the journey's stops and the routes between them, so that the journey is the only way.</summary>
    private static string JourneyMapJson(List<(string Place, string? Date)> journey)
    {
        var map = MapFile.Load(WestfoldMapTests.MapPath);
        var routes = journey.Zip(journey.Skip(1)).Select(leg => map.RoutesFrom(leg.First.Place).Single(r => r.OtherEnd(leg.First.Place) == leg.Second.Place));
        return JsonSerializer.Serialize(new
        {
            name = "A dated journey",
            places = journey.Select(s => map.Place(s.Place)).Select(p => new { id = p.Id, name = p.Name }),
            routes = routes.Select(r => new { id = r.Id, between = new[] { r.PlaceA, r.PlaceB }, travelDays = r.TravelDays, terrain = r.Terrain, danger = r.Danger }),
        });
    }

    /// <summary>The calibrated journeys in the Westfold recipe, in order, each as its stops with their dates if they have one.</summary>
    private static List<List<(string Place, string? Date)>> Journeys()
    {
        using var recipe = JsonDocument.Parse(File.ReadAllText(WestfoldMapTests.RecipePath));
        return recipe.RootElement.GetProperty("calibration").GetProperty("journeys").EnumerateArray()
            .Select(journey => journey.GetProperty("stops").EnumerateArray()
                .Select(stop => (stop.GetProperty("place").GetString()!, stop.TryGetProperty("date", out var date) ? date.GetString() : null))
                .ToList())
            .ToList();
    }
}
