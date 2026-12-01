using LotrTactics.Core.Incidents;
using LotrTactics.Core.Runs;
using LotrTactics.Tests.Armies;
using LotrTactics.Tests.Runs;

namespace LotrTactics.Tests.Incidents;

/// <summary>
/// Armies meet incidents too, after the companies (design §4.1). The scenarios are <see cref="ArmyIncidentScenario"/>s
/// on the test travel map, where the west (good) and the east (evil) field armies and each day brings an incident to
/// every company and army that has one to meet.
/// </summary>
public class ArmyIncidentTests
{
    [Fact]
    public void AnArmyAtAPlaceMeetsAnIncidentThereAndOnlyItsFactionKnows()
    {
        var scenario = ArmyIncidentScenario.Load(
            ArmyScenario.Json(armies: [ArmyScenario.Army("host", "west", "ashford"), ArmyScenario.Army("horde", "east", "coldwell")]),
            IncidentScenario.File(("ashford", ArmyIncidentScenario.Incident("drums", "army"))));
        var run = Run.Start(scenario, seed: 1);

        run.SimulateTick();

        Assert.Equal([new IncidentMet("drums", 0, "host")], run.Incidents);
        var entry = Assert.Single(run.Chronicle.Entries, e => string.Equals(e.Kind, "incident", StringComparison.Ordinal));
        Assert.Equal("23 September 3018: The host meet the drums at Ashford.", entry.Text);
        Assert.Equal(["west"], entry.KnownTo);
    }

    [Fact]
    public void CompaniesNeverMeetArmyIncidentsAndArmiesNeverMeetCompanyIncidents()
    {
        // The scouts and the host both stand at Ashford, which has one incident for each.
        var scenario = ArmyIncidentScenario.Load(
            ArmyScenario.Json(armies: [ArmyScenario.Army("host", "west", "ashford")], scouts: new ArmyScenario.Scouts("west", "ashford")),
            IncidentScenario.File(("ashford", $"{ArmyIncidentScenario.Incident("drums", "army")}, {ArmyIncidentScenario.Incident("letter", "company")}")));
        var run = Run.Start(scenario, seed: 1);

        run.SimulateTicks(3);

        Assert.Equal([new IncidentMet("letter", 0, "scouts"), new IncidentMet("drums", 0, "host")], run.Incidents);
    }

    [Fact]
    public void ACompanyMarchingWithAnArmyMeetsNoIncidentOfItsOwnButItsArmyDoes()
    {
        // The king leads the host from Ashford, so the king's company marches with it. Either can meet either incident.
        var scenario = ArmyIncidentScenario.Load(
            LeaderScenario.JsonWithPeople(
                [LeaderScenario.Led(ArmyScenario.Army("host", "west", "ashford"), "king")],
                [new LeaderScenario.Person("king", "west", "ashford")]),
            IncidentScenario.File(("ashford", $"{ArmyIncidentScenario.Incident("drums", null)}, {ArmyIncidentScenario.Incident("letter", null)}")));
        var run = Run.Start(scenario, seed: 1);

        run.SimulateTicks(3);

        Assert.Equal(["host", "host"], run.Incidents.Select(i => i.Subject));
    }
}
