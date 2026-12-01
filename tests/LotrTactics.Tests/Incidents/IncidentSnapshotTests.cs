using LotrTactics.Core.Incidents;
using LotrTactics.Core.Runs;
using LotrTactics.Core.Snapshots;
using LotrTactics.Tests.Runs;
using LotrTactics.Tests.Scenarios;

namespace LotrTactics.Tests.Incidents;

/// <summary>
/// A run's snapshot carries its incident state (spec, "Run, snapshot, batch and CLI"): the place incidents that have
/// happened, when each common incident last happened, and the delays waiting for the next day. The scenarios are
/// <see cref="IncidentScenario"/>s: the walkers wait at Ashford, the riders at Coldwell and the guard at Dunmere.
/// </summary>
public class IncidentSnapshotTests
{
    [Fact]
    public void TheSnapshotNamesThePlaceIncidentsThatHaveHappenedInTheMapsOrder()
    {
        var scenario = IncidentScenario.Load(
            IncidentScenario.Json(),
            IncidentScenario.File(("ashford", IncidentScenario.Incident("rain")), ("dunmere", IncidentScenario.Incident("mist"))));
        var run = Run.Start(scenario, seed: 1);
        Assert.Empty(run.Snapshot().Incidents.Spent);

        run.SimulateTick();

        Assert.Equal(["rain", "mist"], run.Snapshot().Incidents.Spent);
    }

    [Fact]
    public void TheSnapshotGivesTheTickEachCommonIncidentLastHappenedOnFromWhichItsCooldownRuns()
    {
        // Each day the walkers draw first; the crows rest two days after they happen, the rain is a place incident.
        var scenario = IncidentScenario.Load(
            IncidentScenario.Section(EffectScenario.Json(), """{ "file": "incidents.json", "dailyChance": 1, "cooldown": 2 }"""),
            IncidentScenario.FileWithCommon(IncidentScenario.Incident("crows", template: "{date}: crows over {subject}."), ("coldwell", IncidentScenario.Incident("rain"))));
        var run = Run.Start(scenario, seed: 1);

        run.SimulateTicks(4);

        Assert.Equal([new IncidentMet("crows", 0, "walkers"), new IncidentMet("rain", 0, "riders"), new IncidentMet("crows", 3, "walkers")], run.Incidents);
        Assert.Equal([new CooldownSnapshot("crows", LastMet: 3)], run.Snapshot().Incidents.Cooldowns);
    }

    [Fact]
    public void TheSnapshotGivesTheDelaysWaitingForTheNextDayByTheIdOfWhoMetThem()
    {
        var scenario = IncidentScenario.Load(
            IncidentScenario.Json(),
            IncidentScenario.File(
                ("ashford", IncidentScenario.Incident("storm", LightEffects.Delay(0.5))),
                ("dunmere", IncidentScenario.Incident("fog", LightEffects.Delay(0.75)))));
        var run = Run.Start(scenario, seed: 1);

        run.SimulateTick();
        Assert.Equal([new DelaySnapshot("guard", 0.75m), new DelaySnapshot("walkers", 0.5m)], run.Snapshot().Incidents.Delays);

        run.SimulateTick();
        Assert.Empty(run.Snapshot().Incidents.Delays);
    }

    /// <summary>
    /// A run is restored as the browser rewinds one (ADR-0004): played again from the start, with the same inputs, to the
    /// tick of the snapshot. The restored run stands as the snapshot says, incident state and all, and from there meets
    /// the same incidents as the run that never stopped.
    /// </summary>
    [Fact]
    public void ARunSnapshottedAndRestoredMidWayMeetsTheSameIncidentsAsOneThatNeverStopped()
    {
        const int Days = 12;
        var scenario = Travelling();
        int withState = 0;
        for (ulong seed = 1; seed <= 5; seed++)
        {
            var unstopped = Run.Start(scenario, seed);
            unstopped.SimulateTicks(Days);
            for (int stop = 1; stop < Days; stop++)
            {
                var stopped = Run.Start(scenario, seed);
                stopped.SimulateTicks(stop);
                var saved = RunJson.ReadSnapshot(RunJson.Write(stopped.Snapshot()));
                withState += saved.Incidents is { Spent.Count: > 0, Cooldowns.Count: > 0, Delays.Count: > 0 } ? 1 : 0;

                var restored = Run.Start(scenario, seed);
                restored.SimulateTicks(saved.Tick);

                Assert.Equal(RunJson.Write(saved), RunJson.Write(restored.Snapshot()));
                restored.SimulateTicks(Days - stop);
                stopped.SimulateTicks(Days - stop);
                Assert.Equal(unstopped.Incidents, restored.Incidents);
                Assert.Equal(unstopped.Incidents, stopped.Incidents);
                Assert.Equal(unstopped.Chronicle.Entries, restored.Chronicle.Entries);
            }
        }

        Assert.True(withState > 0, "No snapshot held spent place incidents, cooldowns and delays all at once.");
    }

    /// <summary>
    /// The walkers go from Ashford by Brookend to Coldwell and stay there, and the loner waits at Dunmere, meeting
    /// incidents on half the days: incidents of the places, rain on the road that delays them, and crows anywhere.
    /// </summary>
    private static Core.Scenarios.Scenario Travelling() =>
        IncidentScenario.Load(
            IncidentScenario.Section(
                TestScenario.TravelJson(walkerGoes: "coldwell", friendGoes: "coldwell", withLoner: true),
                """{ "file": "incidents.json", "dailyChance": 0.5, "cooldown": 2 }"""),
            IncidentScenario.FileWithCommon(
                string.Join(
                    ", ",
                    IncidentScenario.With(
                        IncidentScenario.Incident("rain", LightEffects.Delay(0.5), "{date}: rain on {subject}."), """ "where": "route" """),
                    IncidentScenario.Incident("crows", LightEffects.Delay(0.25), "{date}: crows over {subject}.")),
                ("ashford", IncidentScenario.Incident("frost", LightEffects.Delay(0.5))),
                ("brookend", IncidentScenario.Incident("fog", LightEffects.Delay(0.25))),
                ("coldwell", $"{IncidentScenario.Incident("gossip")}, {IncidentScenario.Incident("market")}"),
                ("dunmere", $"{IncidentScenario.Incident("mist")}, {IncidentScenario.Incident("wind")}")));
}
