using LotrTactics.Core.Incidents;
using LotrTactics.Core.Maps;
using LotrTactics.Core.Runs;
using LotrTactics.Tests.Armies;
using LotrTactics.Tests.Runs;
using LotrTactics.Tests.Scenarios;

namespace LotrTactics.Tests.Incidents;

/// <summary>
/// An incident's delay costs the subject part of its next day's travel, and then it travels as before (design §4.1). The
/// walkers set out from Ashford for Coldwell on <see cref="Map"/>: they come to Brookend at the end of the first day, meet
/// its incident there, and go on along the two-day road to Coldwell.
/// </summary>
public class IncidentDelayTests
{
    /// <summary>Ashford to Brookend is one day by road, and Brookend to Coldwell two more. Dunmere lies apart.</summary>
    private const string Map =
        """
        {
          "name": "Delay map",
          "places": [
            { "id": "ashford", "name": "Ashford" },
            { "id": "brookend", "name": "Brookend" },
            { "id": "coldwell", "name": "Coldwell" },
            { "id": "dunmere", "name": "Dunmere" }
          ],
          "routes": [
            { "id": "ashford-brookend", "between": ["ashford", "brookend"], "travelDays": 1, "terrain": "road", "danger": 0 },
            { "id": "brookend-coldwell", "between": ["brookend", "coldwell"], "travelDays": 2, "terrain": "road", "danger": 0 },
            { "id": "coldwell-dunmere", "between": ["coldwell", "dunmere"], "travelDays": 1, "terrain": "road", "danger": 0 }
          ]
        }
        """;

    [Theory]
    [InlineData(0.5, 0.5, 1.5)]
    [InlineData(1, 0, 1)]
    [InlineData(0.25, 0.75, 1.75)]
    public void ADelayedCompanyCoversLessGroundTheNextDayAndThenTravelsAsBefore(double days, double secondDay, double thirdDay)
    {
        var run = Run.Start(Walk(LightEffects.Delay(days)), seed: 1);

        run.SimulateTick();
        Assert.Equal(new AtPlace("brookend"), Walkers(run).Position);
        Assert.Single(run.Incidents);

        run.SimulateTick();
        Assert.Equal(Along(secondDay), Walkers(run).Position);
        run.SimulateTick();
        Assert.Equal(Along(thirdDay), Walkers(run).Position);
    }

    [Theory]
    [InlineData(0.5, 0.5, 1.5)]
    [InlineData(1, 0, 1)]
    public void ADelayedArmyMarchesLessTheNextDayAndThenMarchesAsBefore(double days, double secondDay, double thirdDay)
    {
        // The host of the West marches from Ashford for Coldwell, as the walkers do.
        var scenario = TestScenario.LoadWithFiles(
            ArmyIncidentScenario.WithIncidents(ArmyScenario.Json(armies: [ArmyScenario.Army("host", "west", "ashford", goes: "coldwell")])),
            Map,
            ("incidents.json", IncidentScenario.File(("brookend", IncidentScenario.Incident("mud", LightEffects.Delay(days))))));
        var run = Run.Start(scenario, seed: 1);

        run.SimulateTick();
        Assert.Equal([new IncidentMet("mud", 0, "host")], run.Incidents);

        run.SimulateTick();
        Assert.Equal(Along(secondDay), Host(run).Position);
        run.SimulateTick();
        Assert.Equal(Along(thirdDay), Host(run).Position);
    }

    [Fact]
    public void AnIncidentWithoutADelayCostsNoTravel()
    {
        var run = Run.Start(Walk(IncidentScenario.AdjustPool("hope", -1)), seed: 1);

        run.SimulateTicks(2);

        Assert.Equal(Along(1), Walkers(run).Position);
    }

    /// <summary>The walkers make for Coldwell, and Brookend has one incident with <paramref name="effects"/>.</summary>
    private static Core.Scenarios.Scenario Walk(string effects) =>
        TestScenario.LoadWithFiles(
            IncidentScenario.Section(TestScenario.TravelJson(walkerGoes: "coldwell", friendGoes: "coldwell"), """{ "file": "incidents.json", "dailyChance": 1 }"""),
            Map,
            ("incidents.json", IncidentScenario.File(("brookend", IncidentScenario.Incident("mud", effects)))));

    /// <summary>Where the walkers stand <paramref name="days"/> travel days out of Brookend towards Coldwell.</summary>
    private static Position Along(double days) =>
        days == 0 ? new AtPlace("brookend") : new OnRoute("brookend-coldwell", "brookend", "coldwell", (decimal)days);

    private static Core.Armies.Army Host(Run run) => run.Armies.Single(a => a.Id == "host");

    private static Core.Characters.Company Walkers(Run run) => run.Companies.Single(c => c.Id == "walkers");
}
