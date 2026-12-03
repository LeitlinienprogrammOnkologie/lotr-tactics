using LotrTactics.Core.Batches;
using LotrTactics.Core.Factions;
using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.GoldenRuns;
using LotrTactics.Tests.Scenarios;
using LotrTactics.Tests.Sway;
using static LotrTactics.Tests.Factions.SuccessionScenario;

namespace LotrTactics.Tests.Batches;

/// <summary>
/// Where the factions stood, tallied over a batch (spec "Batch report and CLI"): for each faction, how many runs ended
/// with it on each side, how many saw it change side, with the first seed to replay, and how many saw its leader
/// succeeded. The scenarios are <see cref="SuccessionScenario"/>s with the templates for a change of side, or
/// <see cref="SwayScenario"/>s, where no faction has a leader.
/// </summary>
public class BatchSidesTallyTests
{
    [Fact]
    public void EachFactionsTallyNamesTheFirstSeedInTheRangeWhoseRunSawItChangeSide()
    {
        // The woods are roused onto the good side in about half the runs, and stay neutral in the others.
        var scenario = Load(
            Json(),
            """
            {
              "id": "rousing", "name": "The rousing", "probability": 0.5,
              "preconditions": [ { "kind": "dateWindow", "from": "25 September 3018" } ],
              "effects": [ { "kind": "shiftDisposition", "faction": "woods", "toward": "good", "by": 24 } ],
              "template": "{date}: the rousing."
            }
            """);
        var seeds = new SeedRange(First: 31, Count: 40);

        var woods = Batch.Complete(scenario, seeds).Sides.Single(s => s.Faction == Woods);

        var roused = seeds.InOrder().Select(seed => Run.Complete(scenario, seed)).Where(r => r.SideOfFaction(Woods) == TestSides.Good).ToList();
        Assert.InRange(roused.Count, 1, seeds.Count - 1);
        Assert.Equivalent(
            TwoSided(Woods, "The woods", good: roused.Count, neutral: seeds.Count - roused.Count, evil: 0, changedSide: roused.Count, roused[0].Seed, leaderSucceeded: 0),
            woods,
            strict: true);
    }

    [Fact]
    public void ARunCountsOnceForAFactionThatChangesSideOrHasItsLeaderSucceededMoreThanOnce()
    {
        // The realm falls back to neutral and rejoins the good side, and the king and then the heir are killed.
        var scenario = Load(
            Json(),
            TestScenario.On("24 September 3018", "regicide", Kill("king")),
            TestScenario.On("25 September 3018", "despair", SwayScenario.Shift(Realm, -71)),
            TestScenario.On("26 September 3018", "fratricide", Kill("heir")),
            TestScenario.On("27 September 3018", "hope", SwayScenario.Shift(Realm, +71)));

        var realm = Batch.Complete(scenario, new SeedRange(First: 1, Count: 2)).Sides[0];

        Assert.Equivalent(TwoSided(Realm, "The realm", good: 2, neutral: 0, evil: 0, changedSide: 2, firstSeed: 1, leaderSucceeded: 2), realm, strict: true);
    }

    [Fact]
    public void AScenarioWhereNoFactionHasALeaderTalliesTheSidesOnceAFactionsDispositionMoves()
    {
        var scenario = SwayScenario.Load(SwayScenario.Json(), SwayScenario.Anchor("stirring", SwayScenario.Shift(SwayScenario.Woodfolk, +10)));

        var report = Batch.Complete(scenario, new SeedRange(First: 1, Count: 2));

        Assert.Equivalent(
            new[]
            {
                TwoSided(SwayScenario.West, "The West", good: 2, neutral: 0, evil: 0, changedSide: 0, firstSeed: null, leaderSucceeded: 0),
                TwoSided(SwayScenario.East, "The East", good: 0, neutral: 0, evil: 2, changedSide: 0, firstSeed: null, leaderSucceeded: 0),
                TwoSided(SwayScenario.Woodfolk, "The Woodfolk", good: 0, neutral: 2, evil: 0, changedSide: 0, firstSeed: null, leaderSucceeded: 0),
            },
            report.Sides,
            strict: true);
    }

    [Fact]
    public void EachFactionsTallyCountsTheRunsOnEachOfTheScenariosSidesInDeclarationOrder()
    {
        // The sun and the moon are allied, and the storm hostile to both. Every run, the Woodfolk move 70 toward the Moon.
        var scenario = SwayScenario.Load(
            ThreeSideScenario.Json(),
            SwayScenario.Anchor("stirring", ThreeSideScenario.ShiftToward(SwayScenario.Woodfolk, "moon", 70)));

        var report = Batch.Complete(scenario, new SeedRange(First: 1, Count: 3));

        Assert.Equal(["sun", "moon", "storm"], report.DeclaredSides.Select(s => s.Id));
        Assert.Equal(
            [("west", [3, 0, 0]), ("east", [0, 0, 3]), ("woodfolk", [0, 3, 0])],
            report.Sides.Select(t => (t.Faction, t.OnSides.Select(s => s.Runs).ToList())));
        Assert.Equal((3, 0), (report.Sides[2].On("moon"), report.Sides[2].Neutral));
    }

    [Fact]
    public void AScenarioWhereNoFactionHasALeaderOrMovesTalliesNoSides()
    {
        // The shift could move the woodfolk, but its anchor never fires.
        var scenario = SwayScenario.Load(
            SwayScenario.Json(),
            """
            {
              "id": "stirring", "name": "The stirring", "probability": 0,
              "preconditions": [ { "kind": "dateWindow", "from": "23 September 3018" } ],
              "effects": [ { "kind": "shiftDisposition", "faction": "woodfolk", "toward": "good", "by": 10 } ],
              "template": "{date}: the stirring."
            }
            """);

        Assert.Empty(Batch.Complete(scenario, new SeedRange(First: 1, Count: 3)).Sides);
    }

    [Theory]
    [InlineData("road-to-rivendell")]
    [InlineData("helms-deep")]
    public void TheSlicesOfMilestonesOneAndTwoTallyNoSides(string scenario)
    {
        var report = Batch.Complete(ScenarioFile.Load(scenario == "helms-deep" ? HelmsDeep.ScenarioPath : RoadToRivendellTests.ScenarioPath), new SeedRange(First: 1, Count: 10));

        Assert.Empty(report.Sides);
    }

    /// <summary>
    /// A faction's tally in a scenario of two sides, good and evil: the runs it ended on the good side, neutral and on the
    /// evil side, and the rest as <see cref="FactionSideTally"/> has them.
    /// </summary>
    private static FactionSideTally TwoSided(
        string faction, string name, int good, int neutral, int evil, int changedSide, ulong? firstSeed, int leaderSucceeded) =>
        new(faction, name, [new SideRuns("good", good), new SideRuns("evil", evil)], neutral, changedSide, firstSeed, leaderSucceeded);
}
