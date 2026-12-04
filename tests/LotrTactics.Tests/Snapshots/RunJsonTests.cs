using System.Text.Json.Nodes;
using LotrTactics.Core.Placements;
using LotrTactics.Core.Runs;
using LotrTactics.Core.Snapshots;
using LotrTactics.Tests.Build;
using LotrTactics.Tests.GoldenRuns;
using LotrTactics.Tests.Scenarios;
using DominationScenario = LotrTactics.Tests.Domination.DominationScenario;

namespace LotrTactics.Tests.Snapshots;

/// <summary>
/// Snapshots and chronicle pages written as JSON and read back (ADR-0004, amendment of December 2026), through
/// source-generated metadata so that they work trimmed for WebAssembly.
/// </summary>
public class RunJsonTests
{
    public static TheoryData<string> SliceScenarios => ["road-to-rivendell", "helms-deep"];

    public static string GoldenPath { get; } =
        RepoPaths.At("tests", "LotrTactics.Tests", "GoldenRuns", "helms-deep.seed-1.tick-1.snapshot.json");

    [Theory]
    [MemberData(nameof(SliceScenarios))]
    public void EverySnapshotOfASliceRunReadsBackAsItWasWritten(string scenario)
    {
        var run = Start(scenario);

        while (true)
        {
            var snapshot = run.Snapshot();

            Assert.Equivalent(snapshot, RunJson.ReadSnapshot(RunJson.Write(snapshot)), strict: true);
            if (run.IsOver)
            {
                break;
            }

            run.SimulateTick();
        }
    }

    [Theory]
    [MemberData(nameof(SliceScenarios))]
    public void TheChronicleOfASliceRunReadsBackAsItWasWrittenWithWhoKnowsOfEachEntry(string scenario)
    {
        var run = Start(scenario);
        while (!run.IsOver)
        {
            run.SimulateTick();
        }

        var page = run.Chronicle.After(0);

        var read = RunJson.ReadChroniclePage(RunJson.Write(page));

        Assert.Equal(page.Seen, read.Seen);
        Assert.Equal(page.Entries, read.Entries);
        Assert.Contains(read.Entries, e => e.KnownTo.Count is > 0 and < 3);
    }

    /// <summary>
    /// The golden snapshot: the milestone-2 golden run with placements at seed 1 on 3 March 3019, tick 1
    /// (<see cref="RunSnapshotTests.AfterTheFirstDay"/>). It is compared as JSON, not as text, so it is kept indented for
    /// review. When a change alters it on purpose, write <see cref="RunJson.Write(RunSnapshot)"/> of that snapshot into
    /// it, indented, and review the difference.
    /// </summary>
    [Fact]
    public void TheGoldenSnapshotPinsHowTheGoldenRunWithPlacementsStandsAfterItsFirstDay()
    {
        var golden = JsonNode.Parse(File.ReadAllText(GoldenPath));

        var written = JsonNode.Parse(RunJson.Write(RunSnapshotTests.AfterTheFirstDay().Snapshot()));

        Assert.True(JsonNode.DeepEquals(golden, written), $"The snapshot differs from {GoldenPath}:\n{written}");
    }

    [Fact]
    public void StatesPlacementsAndPositionsAreWrittenAsTheDataFilesNameThem()
    {
        var json = JsonNode.Parse(RunJson.Write(RunSnapshotTests.AfterTheFirstDay().Snapshot()))!;

        Assert.Equal("active", (string?)json["characters"]![0]!["state"]);
        Assert.Equal("standing", (string?)json["anchors"]!.AsArray().Single(a => (string?)a!["id"] == "huorns-gather")!["placements"]![0]!["state"]);
        Assert.Equal("onRoute", (string?)json["armies"]!.AsArray().Single(a => (string?)a!["id"] == "eoreds")!["position"]!["kind"]);
    }

    [Fact]
    public void EverySnapshotOfARunWhoseDispositionsMoveAndWhoseLeaderIsDominatedReadsBackAsItWasWritten()
    {
        // The dominated king pulls the realm to neutral, until the counsellor is moved away and the king goes free.
        var run = Run.Start(
            DominationScenario.Load(
                DominationScenario.Led(DominationScenario.Json(), DominationScenario.Realm, "king", pull: 15),
                TestScenario.On("28 September 3018", "flight", DominationScenario.Move("counsellor", "coldwell"))),
            seed: 1);

        while (true)
        {
            var snapshot = run.Snapshot();

            Assert.Equivalent(snapshot, RunJson.ReadSnapshot(RunJson.Write(snapshot)), strict: true);
            if (run.IsOver)
            {
                break;
            }

            run.SimulateTick();
        }

        Assert.Contains(run.SideChanges, c => c.Faction == DominationScenario.Realm);
    }

    [Fact]
    public void DispositionsLeadersAndDominatorsAreWrittenAsTheDataFilesNameThem()
    {
        var run = Run.Start(DominationScenario.Load(DominationScenario.Led(DominationScenario.Json(), DominationScenario.Realm, "king", pull: 10)), seed: 1);

        var json = JsonNode.Parse(RunJson.Write(run.Snapshot()))!;

        var realm = json["factions"]![0]!;
        Assert.Equal(
            ("good", 80, "king", "good"),
            ((string?)realm["dispositions"]![0]!["side"], (int?)realm["dispositions"]![0]!["disposition"], (string?)realm["leader"], (string?)realm["side"]));
        Assert.Null(json["factions"]![1]!["leader"]);
        Assert.Equal("counsellor", (string?)json["characters"]![0]!["dominatedBy"]);
        Assert.Null(json["characters"]![1]!["dominatedBy"]);
    }

    [Fact]
    public void SomethingThatIsNotASnapshotIsNotReadAsOne()
    {
        Assert.ThrowsAny<System.Text.Json.JsonException>(() => RunJson.ReadSnapshot("""{ "tick": 1, "date": "3 March 3019", "unknown": true }"""));
    }

    private static Run Start(string scenario) =>
        scenario == "helms-deep"
            ? Run.Start(HelmsDeep.Scenario, seed: 1, RunSnapshotTests.Fate)
            : Run.Start(Milestone.Scenario, seed: 1, [new Placement("weathertop", +20, Tick: 2)]);
}
