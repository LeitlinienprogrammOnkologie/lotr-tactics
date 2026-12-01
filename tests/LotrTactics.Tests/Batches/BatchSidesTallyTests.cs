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
            WithSideTemplates(Json()),
            """
            {
              "id": "rousing", "name": "The rousing", "probability": 0.5,
              "preconditions": [ { "kind": "dateWindow", "from": "25 September 3018" } ],
              "effects": [ { "kind": "shiftDisposition", "faction": "woods", "by": 24 } ],
              "template": "{date}: the rousing."
            }
            """);
        var seeds = new SeedRange(First: 31, Count: 40);

        var woods = Batch.Complete(scenario, seeds).Sides.Single(s => s.Faction == Woods);

        var roused = seeds.InOrder().Select(seed => Run.Complete(scenario, seed)).Where(r => r.SideOfFaction(Woods) == Side.Good).ToList();
        Assert.InRange(roused.Count, 1, seeds.Count - 1);
        Assert.Equal(
            new FactionSideTally(Woods, "The woods", Good: roused.Count, Neutral: seeds.Count - roused.Count, Evil: 0, ChangedSide: roused.Count, roused[0].Seed, LeaderSucceeded: 0),
            woods);
    }

    [Fact]
    public void ARunCountsOnceForAFactionThatChangesSideOrHasItsLeaderSucceededMoreThanOnce()
    {
        // The realm falls back to neutral and rejoins the good side, and the king and then the heir are killed.
        var scenario = Load(
            WithSideTemplates(Json()),
            On("24 September 3018", "regicide", Kill("king")),
            On("25 September 3018", "despair", SwayScenario.Shift(Realm, -71)),
            On("26 September 3018", "fratricide", Kill("heir")),
            On("27 September 3018", "hope", SwayScenario.Shift(Realm, +71)));

        var realm = Batch.Complete(scenario, new SeedRange(First: 1, Count: 2)).Sides[0];

        Assert.Equal(new FactionSideTally(Realm, "The realm", Good: 2, Neutral: 0, Evil: 0, ChangedSide: 2, FirstSeed: 1, LeaderSucceeded: 2), realm);
    }

    [Fact]
    public void AScenarioWhereNoFactionHasALeaderTalliesTheSidesOnceAFactionsDispositionMoves()
    {
        var scenario = SwayScenario.Load(SwayScenario.Json(), SwayScenario.Anchor("stirring", SwayScenario.Shift(SwayScenario.Woodfolk, +10)));

        var report = Batch.Complete(scenario, new SeedRange(First: 1, Count: 2));

        Assert.Equal(
            [
                new FactionSideTally(SwayScenario.West, "The West", Good: 2, Neutral: 0, Evil: 0, ChangedSide: 0, FirstSeed: null, LeaderSucceeded: 0),
                new FactionSideTally(SwayScenario.East, "The East", Good: 0, Neutral: 0, Evil: 2, ChangedSide: 0, FirstSeed: null, LeaderSucceeded: 0),
                new FactionSideTally(SwayScenario.Woodfolk, "The Woodfolk", Good: 0, Neutral: 2, Evil: 0, ChangedSide: 0, FirstSeed: null, LeaderSucceeded: 0),
            ],
            report.Sides);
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
              "effects": [ { "kind": "shiftDisposition", "faction": "woodfolk", "by": 10 } ],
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

    private static string WithSideTemplates(string json) =>
        json.Replace("\"templates\": {", "\"templates\": {\n    " + SwayScenario.SideTemplates, StringComparison.Ordinal);
}
