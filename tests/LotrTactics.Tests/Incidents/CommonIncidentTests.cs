using LotrTactics.Core.Incidents;
using LotrTactics.Core.Runs;
using LotrTactics.Tests.Scenarios;

namespace LotrTactics.Tests.Incidents;

/// <summary>
/// Common incidents can happen anywhere: at a place, on a route or both, on some terrains, to one side (design §4.1).
/// </summary>
public class CommonIncidentTests
{
    [Theory]
    [InlineData("brookend", "rain", "23 September 3018: Rain falls on The walkers between Ashford and Brookend.")]
    [InlineData("dunmere", "wolves", "23 September 3018: Wolves follow The walkers between Ashford and Dunmere.")]
    public void ACompanyOnARouteMeetsACommonIncidentOfItsRoutesTerrainOnly(string goes, string expected, string text)
    {
        // The walkers end the first day on the way: on the road to Brookend, or in the forest on the way to Dunmere.
        string common = string.Join(
            ", ",
            IncidentScenario.With(
                IncidentScenario.Incident("rain", template: "{date}: Rain falls on {subject} between {from} and {to}."),
                """ "where": "route", "terrain": ["road"] """),
            IncidentScenario.With(
                IncidentScenario.Incident("wolves", template: "{date}: Wolves follow {subject} between {from} and {to}."),
                """ "where": "route", "terrain": ["forest", "marsh"] """),
            IncidentScenario.With(IncidentScenario.Incident("gossip", template: "{date}: gossip at {place}."), """ "where": "place" """));
        var scenario = IncidentScenario.Load(
            IncidentScenario.Section(TestScenario.TravelJson(walkerGoes: goes, friendGoes: goes), """{ "file": "incidents.json", "dailyChance": 1 }"""),
            IncidentScenario.FileWithCommon(common));
        var run = Run.Start(scenario, seed: 1);

        run.SimulateTick();

        Assert.Equal([new IncidentMet(expected, 0, "walkers")], run.Incidents);
        Assert.Equal(text, Assert.Single(run.Chronicle.Entries, e => string.Equals(e.Kind, "incident", StringComparison.Ordinal)).Text);
    }

    [Theory]
    [InlineData("good", "walkers")]
    [InlineData("evil", "riders")]
    public void TheSideFilterKeepsAnIncidentToCompaniesOfThatSide(string side, string subject)
    {
        // The walkers (of the travellers, good) wait at Ashford, the riders (of the hunters, evil) at Coldwell.
        var scenario = IncidentScenario.Load(
            IncidentScenario.Json(),
            IncidentScenario.File(
                ("ashford", IncidentScenario.With(IncidentScenario.Incident("omen"), $"\"side\": \"{side}\"")),
                ("coldwell", IncidentScenario.With(IncidentScenario.Incident("sign"), $"\"side\": \"{side}\""))));
        var run = Run.Start(scenario, seed: 1);

        run.SimulateTick();

        Assert.Equal([subject], run.Incidents.Select(i => i.Subject));
    }
}
