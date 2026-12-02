using LotrTactics.Core.Batches;
using LotrTactics.Core.Runs;

namespace LotrTactics.Tests.Incidents;

/// <summary>
/// A batch tallies incidents for the tuner (spec, "Run, snapshot, batch and CLI"): for each incident, how many runs saw it
/// happen, and the first seed that did. The scenarios are <see cref="IncidentScenario"/>s: the walkers (of the
/// travellers, good) wait at Ashford, the riders (of the hunters, evil) at Coldwell and the guard (good) at Dunmere.
/// </summary>
public class IncidentBatchTests
{
    [Fact]
    public void ABatchCountsTheRunsThatSawEachIncidentInTheScenariosOrder()
    {
        // Every day brings an incident to whoever has one to meet: the walkers meet the rain, which only the good meet, on
        // the first day, and the riders the crows, which only the evil meet. Nobody ever comes to Brookend for its fog.
        var scenario = IncidentScenario.Load(
            IncidentScenario.Json(),
            IncidentScenario.FileWithCommon(
                string.Join(
                    ", ",
                    IncidentScenario.With(IncidentScenario.Incident("crows", template: "{date}: crows over {subject}."), """ "side": "evil" """),
                    IncidentScenario.With(IncidentScenario.Incident("rain"), """ "side": "good", "where": "place" """)),
                ("brookend", IncidentScenario.Incident("fog"))));

        var report = Batch.Complete(scenario, new SeedRange(First: 4, Count: 6));

        Assert.Equal(
            [
                new IncidentTally("fog", "the fog", Runs: 0, FirstSeed: null),
                new IncidentTally("crows", "the crows", Runs: 6, FirstSeed: 4),
                new IncidentTally("rain", "the rain", Runs: 6, FirstSeed: 4),
            ],
            report.Incidents);
    }

    [Fact]
    public void EachIncidentsTallyNamesTheFirstSeedInTheRangeWhoseRunSawItSoThatRunCanBeReplayed()
    {
        // The walkers wait at Ashford for the rain, which comes on few days, so only some runs see it.
        var scenario = IncidentScenario.Load(
            IncidentScenario.Json(dailyChance: "0.02"), IncidentScenario.Here(IncidentScenario.Incident("rain")));
        var seeds = new SeedRange(First: 11, Count: 30);

        var report = Batch.Complete(scenario, seeds);

        var saw = seeds.InOrder().Where(seed => Run.Complete(scenario, seed).Incidents.Any(i => string.Equals(i.Incident, "rain", StringComparison.Ordinal))).ToList();
        Assert.InRange(saw.Count, 1, seeds.Count - 1);
        Assert.Equal([new IncidentTally("rain", "the rain", saw.Count, saw[0])], report.Incidents);
    }

    [Fact]
    public void AScenarioWithoutIncidentsTalliesNone()
    {
        var report = Batch.Complete(IncidentScenario.Load(Runs.EffectScenario.Json(), "{}"), new SeedRange(First: 1, Count: 2));

        Assert.Empty(report.Incidents);
    }
}
