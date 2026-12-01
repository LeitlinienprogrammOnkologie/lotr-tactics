using LotrTactics.Core.Incidents;
using LotrTactics.Core.Runs;
using LotrTactics.Tests.Runs;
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

    [Fact]
    public void ACommonIncidentDoesNotRecurWithinItsCooldownForAnyoneAndCanAfterIt()
    {
        // The walkers, the riders and the guard each wait at a place; the walkers draw first each day.
        var scenario = IncidentScenario.Load(
            IncidentScenario.Section(EffectScenario.Json(), """{ "file": "incidents.json", "dailyChance": 1, "cooldown": 2 }"""),
            IncidentScenario.FileWithCommon(IncidentScenario.Incident("crows", template: "{date}: crows over {subject}.")));
        var run = Run.Start(scenario, seed: 1);

        run.SimulateTicks(7);

        Assert.Equal([new IncidentMet("crows", 0, "walkers"), new IncidentMet("crows", 3, "walkers"), new IncidentMet("crows", 6, "walkers")], run.Incidents);
    }

    [Fact]
    public void AtAPlaceItsIncidentsAndTheCommonOnesAreDrawnTogetherByWeight()
    {
        // At Ashford, the walkers meet the rain (a place incident of weight 1) or the gossip (a common one of weight 3).
        var scenario = IncidentScenario.Load(
            IncidentScenario.Json(),
            IncidentScenario.FileWithCommon(
                IncidentScenario.With(IncidentScenario.Incident("gossip", weight: "3"), """ "where": "place" """),
                ("ashford", IncidentScenario.Incident("rain"))));

        var met = Enumerable.Range(1, 400).Select(i => (ulong)i).Select(seed =>
        {
            var run = Run.Start(scenario, seed);
            run.SimulateTick();
            return run.Incidents.Single(i => string.Equals(i.Subject, "walkers", StringComparison.Ordinal)).Incident;
        }).ToList();

        Assert.Equal(400, met.Count(i => i is "gossip" or "rain"));
        Assert.InRange(met.Count(i => i is "gossip"), 270, 330);
    }

    [Fact]
    public void NothingFittingMeansNoEntryAndNoEffect()
    {
        // The walkers wait at Ashford, whose one incident they meet on the first day. After that, no incident fits them:
        // one common incident is for routes, the other for the riders' side, which the riders meet each day.
        var scenario = IncidentScenario.Load(
            IncidentScenario.Json(),
            IncidentScenario.FileWithCommon(
                string.Join(
                    ", ",
                    IncidentScenario.With(IncidentScenario.Incident("mud", IncidentScenario.AdjustPool("hope", -10), "{date}: mud."), """ "where": "route" """),
                    IncidentScenario.With(IncidentScenario.Incident("howl", IncidentScenario.AdjustPool("hope", -10), "{date}: howl."), """ "side": "evil" """)),
                ("ashford", IncidentScenario.Incident("rain"))));
        var run = Run.Start(scenario, seed: 1);
        run.SimulateTick();
        var before = (run.PoolsOf("walker"), run.PoolsOf("friend"));

        run.SimulateTick();

        Assert.DoesNotContain(run.Incidents, i => i.Tick == 1 && string.Equals(i.Subject, "walkers", StringComparison.Ordinal));
        Assert.Equal(before.Item1, run.PoolsOf("walker"));
        Assert.Equal(before.Item2, run.PoolsOf("friend"));
        Assert.Equal(
            ["23 September 3018: howl.", "24 September 3018: howl."],
            run.Chronicle.Entries.Where(e => string.Equals(e.Kind, "incident", StringComparison.Ordinal)).Skip(1).Select(e => e.Text));
    }
}
