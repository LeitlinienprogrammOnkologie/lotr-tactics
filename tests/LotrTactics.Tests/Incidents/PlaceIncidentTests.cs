using LotrTactics.Core.Characters;
using LotrTactics.Core.Incidents;
using LotrTactics.Core.Runs;
using LotrTactics.Tests.Encounters;
using LotrTactics.Tests.Runs;
using LotrTactics.Tests.Scenarios;

namespace LotrTactics.Tests.Incidents;

/// <summary>
/// A company meets the incidents of a place on a day it comes to that place or passes through it (design §4.1). One that
/// stays at a place all day meets none of that place's incidents. On the test map the walkers, making for Coldwell, are on
/// the road on the first day, pass through Brookend on the second and come to Coldwell on the third, where they stay.
/// </summary>
public class PlaceIncidentTests
{
    [Fact]
    public void ACompanyPassingThroughAPlaceMeetsItsIncidentThatDayAndOnlyItsFactionsKnow()
    {
        // The walkers, of the travellers, make for Coldwell; the riders, of the hunters, wait at Dunmere and hunt no one.
        string json = EncounterScenario.Json(friend: new Stats(), walkerGoes: "coldwell", ridersAt: "dunmere", riderHunts: null);
        var scenario = IncidentScenario.Load(
            IncidentScenario.Section(json, """{ "file": "incidents.json", "dailyChance": 1 }"""),
            IncidentScenario.File(("brookend", IncidentScenario.Incident("rain", IncidentScenario.AdjustPool("hope", -10)))));
        var run = Run.Start(scenario, seed: 1);

        run.SimulateTicks(2);

        Assert.Equal([new IncidentMet("rain", 1, "walkers")], run.Incidents);
        var entry = Assert.Single(run.Chronicle.Entries, e => string.Equals(e.Kind, "incident", StringComparison.Ordinal));
        Assert.Equal("24 September 3018: The walkers meet the rain at Brookend.", entry.Text);
        Assert.Equal([EncounterScenario.Travellers], entry.KnownTo);
        Assert.Equal(new Pools(Will: 100, Hope: 90), run.PoolsOf("walker"));
        Assert.Equal(new Pools(Will: 100, Hope: 90), run.PoolsOf("friend"));
    }

    [Fact]
    public void ACompanyMeetsAPlacesIncidentOnTheDayItComesThereButNotOnTheDaysItStays()
    {
        var run = Run.Start(Walking(("coldwell", $"{IncidentScenario.Incident("rain")}, {IncidentScenario.Incident("fog")}")), seed: 1);

        run.SimulateTicks(6);

        var met = Assert.Single(run.Incidents);
        Assert.Equal((2, "walkers"), (met.Tick, met.Subject));
        Assert.Contains(met.Incident, new[] { "rain", "fog" });
    }

    [Fact]
    public void ACompanyThatStaysAtAPlaceFromTheStartMeetsNoneOfItsIncidents()
    {
        // The walkers wait at Ashford, the riders at Coldwell and the guard at Dunmere.
        var scenario = IncidentScenario.Load(
            IncidentScenario.Json(),
            IncidentScenario.File(
                ("ashford", IncidentScenario.Incident("rain")),
                ("coldwell", IncidentScenario.Incident("fog")),
                ("dunmere", IncidentScenario.Incident("mist"))));
        var run = Run.Start(scenario, seed: 1);

        run.SimulateTicks(4);

        Assert.Empty(run.Incidents);
    }

    [Fact]
    public void APlaceIncidentHappensOnceWhoeverMeetsIt()
    {
        // Two companies pass through Brookend on the second day; the walkers draw first and spend its one incident.
        var run = Run.Start(Walking(("brookend", IncidentScenario.Incident("rain")), alsoWalking: true), seed: 1);

        run.SimulateTicks(4);

        Assert.Equal([new IncidentMet("rain", 1, "walkers")], run.Incidents);
    }

    [Fact]
    public void ACompanyThatEndsTheDayOnARouteWithoutPassingAPlaceMeetsNoPlaceIncident()
    {
        var run = Run.Start(Walking(("ashford", IncidentScenario.Incident("rain")), ("brookend", IncidentScenario.Incident("dust"))), seed: 1);

        run.SimulateTick();

        Assert.Empty(run.Incidents);
    }

    /// <summary>
    /// The walkers making for Coldwell, meeting an incident each day from an incidents file whose places list
    /// <paramref name="places"/>. With <paramref name="alsoWalking"/>, a second company, the loners, sets out from Ashford
    /// for Coldwell with them.
    /// </summary>
    private static Core.Scenarios.Scenario Walking(params (string Place, string Incidents)[] places) => Walking(places[0], alsoWalking: false, places[1..]);

    private static Core.Scenarios.Scenario Walking((string Place, string Incidents) first, bool alsoWalking, params (string Place, string Incidents)[] more)
    {
        string json = TestScenario.TravelJson(walkerGoes: "coldwell", friendGoes: "coldwell");
        if (alsoWalking)
        {
            json = TestScenario.Replace(json, """{ "id": "friend",""", """{ "id": "second", "name": "The second", "goals": [{ "kind": "reachPlace", "place": "coldwell", "weight": 1 }] }, { "id": "friend",""");
            json = TestScenario.Replace(
                json,
                "\"members\": [\"walker\", \"friend\"], \"at\": \"ashford\" }",
                "\"members\": [\"walker\", \"friend\"], \"at\": \"ashford\" }, { \"id\": \"seconds\", \"name\": \"The seconds\", \"members\": [\"second\"], \"at\": \"ashford\" }");
        }

        return IncidentScenario.Load(
            IncidentScenario.Section(json, """{ "file": "incidents.json", "dailyChance": 1 }"""),
            IncidentScenario.File([first, .. more]));
    }
}
