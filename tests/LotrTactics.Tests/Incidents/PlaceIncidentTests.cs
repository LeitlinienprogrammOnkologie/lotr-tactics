using LotrTactics.Core.Characters;
using LotrTactics.Core.Incidents;
using LotrTactics.Core.Runs;
using LotrTactics.Tests.Encounters;
using LotrTactics.Tests.Runs;
using LotrTactics.Tests.Scenarios;

namespace LotrTactics.Tests.Incidents;

/// <summary>
/// A company meets the incidents of the place it stands at (design §4.1). The scenarios are
/// <see cref="IncidentScenario"/>s: the walkers (the walker and the friend) wait at Ashford, the riders at Coldwell and
/// the guard at Dunmere, and each day brings an incident to every company that has one to meet.
/// </summary>
public class PlaceIncidentTests
{
    [Fact]
    public void ACompanyAtAPlaceWithAnIncidentMeetsItThatDayAndOnlyItsFactionsKnow()
    {
        var scenario = IncidentScenario.Load(
            IncidentScenario.Json(),
            IncidentScenario.File(("ashford", IncidentScenario.Incident("rain", IncidentScenario.AdjustPool("hope", -10)))));
        var run = Run.Start(scenario, seed: 1);

        run.SimulateTick();

        var entry = Assert.Single(run.Chronicle.Entries, e => string.Equals(e.Kind, "incident", StringComparison.Ordinal));
        Assert.Equal("23 September 3018: The walkers meet the rain at Ashford.", entry.Text);
        Assert.Equal([EncounterScenario.Travellers], entry.KnownTo);
        Assert.Equal(new Pools(Will: 100, Hope: 90), run.PoolsOf("walker"));
        Assert.Equal(new Pools(Will: 100, Hope: 90), run.PoolsOf("friend"));
    }

    [Fact]
    public void APlaceIncidentHappensOnceAndAPlaceWhoseIncidentsAreSpentYieldsNothing()
    {
        var scenario = IncidentScenario.Load(
            IncidentScenario.Json(),
            IncidentScenario.File(
                ("ashford", $"{IncidentScenario.Incident("rain")}, {IncidentScenario.Incident("fog")}"),
                ("dunmere", IncidentScenario.Incident("mist"))));
        var run = Run.Start(scenario, seed: 1);

        run.SimulateTicks(4);

        var walkers = run.Incidents.Where(i => string.Equals(i.Subject, "walkers", StringComparison.Ordinal)).ToList();
        Assert.Equal(["fog", "rain"], walkers.Select(i => i.Incident).Order(StringComparer.Ordinal));
        Assert.Equal([0, 1], walkers.Select(i => i.Tick));
        Assert.Equal([new IncidentMet("mist", 0, "guard")], run.Incidents.Where(i => string.Equals(i.Subject, "guard", StringComparison.Ordinal)));
        Assert.Equal(3, run.Chronicle.Entries.Count(e => string.Equals(e.Kind, "incident", StringComparison.Ordinal)));
    }

    [Fact]
    public void ACompanyThatEndsTheDayOnARouteMeetsNoPlaceIncident()
    {
        // The walkers leave Ashford for Brookend, a day and a half away, so they end the first day on the way.
        var scenario = IncidentScenario.Load(
            IncidentScenario.Section(TestScenario.TravelJson(walkerGoes: "brookend", friendGoes: "brookend"), """{ "file": "incidents.json", "dailyChance": 1 }"""),
            IncidentScenario.File(("ashford", IncidentScenario.Incident("rain")), ("brookend", IncidentScenario.Incident("dust"))));
        var run = Run.Start(scenario, seed: 1);

        run.SimulateTick();

        Assert.Empty(run.Incidents);
    }
}
