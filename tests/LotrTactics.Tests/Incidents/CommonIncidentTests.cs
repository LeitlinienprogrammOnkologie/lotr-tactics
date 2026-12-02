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
        // The walkers (of the travellers, good) wait at Ashford, the riders (of the hunters, evil) at Coldwell. The guard,
        // also good, draws after both, when the omen is resting for the day.
        var scenario = IncidentScenario.Load(
            IncidentScenario.Json(),
            IncidentScenario.Here(IncidentScenario.With(IncidentScenario.Incident("omen"), $"\"side\": \"{side}\"")));
        var run = Run.Start(scenario, seed: 1);

        run.SimulateTick();

        Assert.Equal([subject], run.Incidents.Select(i => i.Subject));
    }

    [Fact]
    public void ACommonIncidentRestsForEveryoneForItsCooldownAndThenGoesToSomeoneWhoHasNotMetIt()
    {
        // The walkers, the riders and the guard each wait at a place, and draw in that order each day.
        var scenario = IncidentScenario.Load(
            IncidentScenario.Section(EffectScenario.Json(), """{ "file": "incidents.json", "dailyChance": 1, "cooldown": 2 }"""),
            IncidentScenario.FileWithCommon(IncidentScenario.Incident("crows", template: "{date}: crows over {subject}.")));
        var run = Run.Start(scenario, seed: 1);

        run.SimulateTicks(10);

        Assert.Equal([new IncidentMet("crows", 0, "walkers"), new IncidentMet("crows", 3, "riders"), new IncidentMet("crows", 6, "guard")], run.Incidents);
    }

    [Fact]
    public void ACompanyMeetsEachCommonIncidentAtMostOnce()
    {
        // Only the riders are on the evil side, so only they can meet the two incidents, one a day, and then no more.
        string common = string.Join(
            ", ",
            IncidentScenario.With(IncidentScenario.Incident("crows", template: "{date}: crows over {subject}."), """ "side": "evil" """),
            IncidentScenario.With(IncidentScenario.Incident("owls", template: "{date}: owls over {subject}."), """ "side": "evil" """));
        var scenario = IncidentScenario.Load(
            IncidentScenario.Section(EffectScenario.Json(), """{ "file": "incidents.json", "dailyChance": 1 }"""),
            IncidentScenario.FileWithCommon(common));
        var run = Run.Start(scenario, seed: 1);

        run.SimulateTicks(6);

        Assert.Equal(["riders", "riders"], run.Incidents.Select(i => i.Subject));
        Assert.Equal(["crows", "owls"], run.Incidents.Select(i => i.Incident).Order(StringComparer.Ordinal));
        Assert.Equal([0, 1], run.Incidents.Select(i => i.Tick));
    }

    [Fact]
    public void AtAPlaceItsIncidentsAndTheCommonOnesAreDrawnTogetherByWeight()
    {
        // The walkers come to Coldwell on the third day and stop there. They meet the rain (Coldwell's incident, of weight
        // 1) or the gossip (a common one for places, of weight 3). On the way, neither fits.
        var scenario = IncidentScenario.Load(
            IncidentScenario.Section(TestScenario.TravelJson(walkerGoes: "coldwell", friendGoes: "coldwell"), """{ "file": "incidents.json", "dailyChance": 1 }"""),
            IncidentScenario.FileWithCommon(
                IncidentScenario.With(IncidentScenario.Incident("gossip", weight: "3"), """ "where": "place" """),
                ("coldwell", IncidentScenario.Incident("rain"))));

        var met = Enumerable.Range(1, 400).Select(i => (ulong)i).Select(seed =>
        {
            var run = Run.Start(scenario, seed);
            run.SimulateTicks(3);
            return Assert.Single(run.Incidents, i => i.Tick == 2).Incident;
        }).ToList();

        Assert.Equal(400, met.Count(i => i is "gossip" or "rain"));
        Assert.InRange(met.Count(i => i is "gossip"), 270, 330);
    }

    [Fact]
    public void NothingFittingMeansNoEntryAndNoEffect()
    {
        // The walkers wait at Ashford, and no incident fits them: one is for routes, the other for the riders' side, which
        // the riders meet on the first day, and never again.
        var scenario = IncidentScenario.Load(
            IncidentScenario.Json(),
            IncidentScenario.FileWithCommon(
                string.Join(
                    ", ",
                    IncidentScenario.With(IncidentScenario.Incident("mud", IncidentScenario.AdjustPool("hope", -10), "{date}: mud."), """ "where": "route" """),
                    IncidentScenario.With(IncidentScenario.Incident("howl", IncidentScenario.AdjustPool("hope", -10), "{date}: howl."), """ "side": "evil" """))));
        var run = Run.Start(scenario, seed: 1);
        var before = (run.PoolsOf("walker"), run.PoolsOf("friend"));

        run.SimulateTicks(3);

        Assert.Equal([new IncidentMet("howl", 0, "riders")], run.Incidents);
        Assert.Equal(before.Item1, run.PoolsOf("walker"));
        Assert.Equal(before.Item2, run.PoolsOf("friend"));
        Assert.Equal(["23 September 3018: howl."], run.Chronicle.Entries.Where(e => string.Equals(e.Kind, "incident", StringComparison.Ordinal)).Select(e => e.Text));
    }
}
