using System.Text.Json;
using LotrTactics.Tests.Build;

namespace LotrTactics.Tests.GoldenRuns;

/// <summary>
/// The canonical way through the milestone is one the scenario can lead to without forcing it (ADR-0001): some runs
/// follow the books' journey, as the map's calibration records it (Appendix B and Book I), stop by stop and keeping
/// every date, and the river carries Frodo to Rivendell on 20 October.
/// </summary>
public class CanonicalWayTests
{
    [Fact]
    public void SomeRunsFollowTheBooksJourneyKeepingEveryDateAndReachRivendellOn20October()
    {
        var map = Milestone.Scenario.Map;
        var journey = Journey();
        Assert.Equal(("hobbiton", "rivendell"), (journey[0].Place, journey[^1].Place));
        var stops = journey.Skip(1).SkipLast(1).ToList();

        var canonical = Enumerable.Range(1, 50)
            .Select(seed => Milestone.Play((ulong)seed))
            .Where(run => run.EndedBy == "frodo-reaches-rivendell" && run.Chronicle.Entries[^1].Date == "20 October 3018")
            .Where(run =>
            {
                var arrivals = run.Chronicle.Entries
                    .Where(e => e.Text.StartsWith($"{e.Date}: Frodo and his companions come to ", StringComparison.Ordinal))
                    .ToList();
                return arrivals.Count == stops.Count
                    && arrivals.Zip(stops).All(a =>
                        a.First.Text.EndsWith($" come to {map.Place(a.Second.Place).Name}.", StringComparison.Ordinal)
                        && (a.Second.Date is null || a.First.Date == a.Second.Date));
            })
            .ToList();

        Assert.NotEmpty(canonical);
        Assert.All(canonical, run => Assert.All(
            ["black-riders-in-the-shire", "strider-joins-at-bree", "weathertop", "glorfindels-ride", "ford-of-bruinen"],
            anchor => Assert.Contains(run.AnchorRolls, r => r.Anchor == anchor && r.Fired)));
    }

    /// <summary>The stops of the journey the map's travel days are calibrated to, in order, with their dates if dated.</summary>
    private static List<(string Place, string? Date)> Journey()
    {
        using var recipe = JsonDocument.Parse(File.ReadAllText(RepoPaths.Fixture("road-to-rivendell", "maps", "road-to-rivendell.import.json")));
        return [.. recipe.RootElement.GetProperty("calibration").GetProperty("journeys")[0].GetProperty("stops").EnumerateArray()
            .Select(stop => (stop.GetProperty("place").GetString()!, stop.TryGetProperty("date", out var date) ? date.GetString() : null))];
    }
}
