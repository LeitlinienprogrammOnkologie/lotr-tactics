using System.Text.Json;
using LotrTactics.Core.Calendars;
using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;
using LotrTactics.MapImport;
using LotrTactics.Tests.Scenarios;

namespace LotrTactics.Tests.MapImport;

/// <summary>
/// The milestone map's travel days are calibrated against the hobbits' journey from Hobbiton to Rivendell as the books
/// date it, mostly in Appendix B (design §5). The dated journey is part of the import recipe beside the map.
/// </summary>
public class CanonicalJourneyTests
{
    [Fact]
    public void TheJourneySetsOutFromHobbitonOn23September3018()
    {
        Assert.Equal(("hobbiton", "23 September 3018"), Journey()[0]);
    }

    [Theory]
    [InlineData("old-forest", "26 September 3018")] // the hobbits reach Bombadil's house
    [InlineData("barrow-downs", "28 September 3018")] // a Barrow-wight takes them
    [InlineData("bree", "29 September 3018")]
    [InlineData("weathertop", "6 October 3018")] // the camp below the hill is attacked that night
    [InlineData("last-bridge", "13 October 3018")]
    [InlineData("ford-of-bruinen", "20 October 3018")]
    public void TheJourneyHasTheDatesOfAppendixB(string place, string date)
    {
        Assert.Contains((place, date), Journey());
    }

    [Fact]
    public void HobbitsTakingTheJourneyWithNoHuntersArriveWithinADayOfEachDate()
    {
        var journey = Journey();
        var scenario = TestScenario.Load(ScenarioJson(journey), JourneyMapJson(journey));

        var run = Run.Complete(scenario, seed: 1);

        var map = scenario.Map;
        var ticks = run.Chronicle.Entries.Where(e => e.Text.StartsWith("arrive ", StringComparison.Ordinal))
            .ToDictionary(e => map.Places.Single(p => p.Name == e.Text["arrive ".Length..]).Id, e => e.Tick);
        ticks[journey[0].Place] = run.Chronicle.Entries.Single(e => e.Text == $"leave {map.Place(journey[0].Place).Name}").Tick;
        var dated = journey.Where(s => s.Date is not null).Select(s => (s.Place, Date: scenario.Calendar.Parse(s.Date!))).ToList();
        var late = dated.Where(s => !ticks.TryGetValue(s.Place, out int tick) || Math.Abs(tick - TicksFrom(scenario, s.Date)) > 1)
            .Select(s => $"{s.Place}: {scenario.Calendar.Format(s.Date)} in the books, " +
                (ticks.TryGetValue(s.Place, out int tick) ? $"tick {tick} in the run, not {TicksFrom(scenario, s.Date)}" : "never reached in the run"))
            .ToList();

        Assert.True(late.Count == 0, string.Join("\n", late));
        Assert.Equal("frodo-reaches-the-end", run.EndedBy);
    }

    [FactWhenMapLayersArePresent]
    public void EveryOtherRouteGoesAtThePaceTheDatedJourneySetsForItsTerrain()
    {
        var import = MapImporter.Import(MilestoneMapTests.RecipePath);
        using var positions = JsonDocument.Parse(import.PositionsJson);
        var metres = positions.RootElement.GetProperty("routes").EnumerateArray()
            .ToDictionary(r => r.GetProperty("id").GetString()!, r => r.GetProperty("lengthMetres").GetDouble());
        var map = MapFile.Load(MilestoneMapTests.MapPath);
        var journey = Journey();
        int lastDate = journey.FindLastIndex(s => s.Date is not null);
        var dated = journey.Take(lastDate).Zip(journey.Skip(1).Take(lastDate))
            .Select(leg => map.RoutesFrom(leg.First.Place).Single(r => r.OtherEnd(leg.First.Place) == leg.Second.Place))
            .ToList();
        var kmPerDay = dated.GroupBy(r => r.Terrain).ToDictionary(g => g.Key, g => g.Sum(r => metres[r.Id]) / 1000 / g.Sum(r => (double)r.TravelDays));

        Assert.Equal(map.Routes.Select(r => r.Terrain).Distinct().Order(), kmPerDay.Keys.Order());
        foreach (var route in map.Routes.Except(dated))
        {
            double days = metres[route.Id] / 1000 / kmPerDay[route.Terrain];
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
    /// The four hobbits set out on the journey's first date from its first stop, with Frodo making for its last stop.
    /// No one else is about: no factions, no anchors.
    /// </summary>
    private static string ScenarioJson(List<(string Place, string? Date)> journey) =>
        $$"""
        {
          "name": "The dated journey",
          "calendar": "{{TestScenario.ShireCalendar}}",
          "map": "map.json",
          "start": "{{journey[0].Date}}",
          {{TestScenario.Sides}}
          "templates": { "start": "{date}: start", "departure": "leave {from}", "arrival": "arrive {place}" },
          "characters": [
            { "id": "frodo", "name": "Frodo", "goals": [ { "kind": "reachPlace", "place": "{{journey[^1].Place}}", "weight": 1 } ] },
            { "id": "sam", "name": "Sam" },
            { "id": "merry", "name": "Merry" },
            { "id": "pippin", "name": "Pippin" }
          ],
          "companies": [ { "id": "hobbits", "name": "The hobbits", "members": ["frodo", "sam", "merry", "pippin"], "at": "{{journey[0].Place}}" } ],
          "endConditions": [
            { "kind": "reaches", "id": "frodo-reaches-the-end", "character": "frodo", "place": "{{journey[^1].Place}}", "template": "{date}: {character} reaches {place}." },
            { "kind": "date", "id": "deadline", "date": "30 October 3018", "template": "{date}: out of time." }
          ]
        }
        """;

    /// <summary>The committed milestone map cut down to the journey's stops and the routes between them, so that the journey is the only way.</summary>
    private static string JourneyMapJson(List<(string Place, string? Date)> journey)
    {
        var map = MapFile.Load(MilestoneMapTests.MapPath);
        var routes = journey.Zip(journey.Skip(1)).Select(leg => map.RoutesFrom(leg.First.Place).Single(r => r.OtherEnd(leg.First.Place) == leg.Second.Place));
        return JsonSerializer.Serialize(new
        {
            name = "The dated journey",
            places = journey.Select(s => map.Place(s.Place)).Select(p => new { id = p.Id, name = p.Name }),
            routes = routes.Select(r => new { id = r.Id, between = new[] { r.PlaceA, r.PlaceB }, travelDays = r.TravelDays, terrain = r.Terrain, danger = r.Danger }),
        });
    }

    /// <summary>The stops of the calibrated journey in the milestone recipe, in order, each with its date if it has one.</summary>
    private static List<(string Place, string? Date)> Journey()
    {
        using var recipe = JsonDocument.Parse(File.ReadAllText(MilestoneMapTests.RecipePath));
        return recipe.RootElement.GetProperty("calibration").GetProperty("journeys")[0].GetProperty("stops").EnumerateArray()
            .Select(stop => (stop.GetProperty("place").GetString()!, stop.TryGetProperty("date", out var date) ? date.GetString() : null))
            .ToList();
    }
}
