using LotrTactics.Core.Placements;
using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;
using LotrTactics.Core.Snapshots;
using LotrTactics.Tests.Runs;
using LotrTactics.Tests.Scenarios;

namespace LotrTactics.Tests.Snapshots;

/// <summary>
/// What a snapshot tells Fate's panel of a whole war (design §3, §11, spec "CLI, snapshot and viewer"): what each anchor is and
/// where it comes from, and where the scenario prices Fate's points by the odds, a hinge's chance once the early bonus counts,
/// what a withdrawal would return, and the price itself. The scenario starts on 23 September 3018 (tick 0). Its hinge, the
/// turn, rolls at an even chance on tick 30, its budget is 12, and points that have stood 10 days count one and a half times.
/// </summary>
public class HingeSnapshotTests
{
    private static Scenario Scenario { get; } = ScenarioFolder.Of(
            TestScenario.Replace(
                TestScenario.Json("23 September 3018", "30 October 3018"),
                "\"endConditions\": [",
                """
                "fate": { "budget": 12, "odds": { "perPoint": 2, "limit": 4, "early": { "days": 10, "factor": 1.5 }, "withdrawal": { "returns": 0.5 } } },
                  "endConditions": [
                """),
            (
                "arcs/road.json",
                $$"""
                {
                  "arc": "The road",
                  "anchors": [
                    {{Anchor("turn", "\"hinge\": true, \"probability\": 0.5", from: "23 October 3018")}},
                    {{Anchor("omen", "\"follows\": \"turn\", \"probability\": 0.95", from: "24 October 3018")}}
                  ]
                }
                """))
        .Load();

    [Fact]
    public void AnAnchorsSnapshotSaysWhetherItIsAHingeItsSourceItsArcAndWhatItFollows()
    {
        var anchors = Run.Start(Scenario, seed: 1).Snapshot().Anchors;

        Assert.Equal(
            [("turn", true, "a legend of the turn", "The road", null), ("omen", false, "a legend of the omen", "The road", "turn")],
            anchors.Select(a => (a.Id, a.Hinge, a.Source, a.Arc, a.Follows)));
    }

    /// <summary>
    /// Worked by hand: at an even chance the odds are 2 to the power of what the points count, to 1. With one point from tick 0
    /// and two from tick 5, that's 3 on tick 5 (8 to 1), 3.5 once the first is early, and 4.5 once both are.
    /// </summary>
    [Fact]
    public void AHingesSnapshotGivesItsChanceNowAndOnceTheEarlyBonusCountsForEveryPointThatStandsNow()
    {
        var run = Run.Start(Scenario, seed: 1, [new Placement("turn", +1, Tick: 0), new Placement("turn", +2, Tick: 5)]);

        Assert.Equal(
            [(0.666667, 0.738796), (0.888889, 0.957676), (0.918790, 0.957676), (0.957676, 0.957676)],
            new[] { 0, 5, 10, 15 }.Select(ChancesOn));

        (double Now, double? OnceEarly) ChancesOn(int tick)
        {
            run.SimulateTicks(tick - run.Tick);
            var turn = run.Snapshot().Anchors[0];
            return (Math.Round(turn.Probability, 6), turn.EarlyProbability is { } early ? Math.Round(early, 6) : null);
        }
    }

    [Fact]
    public void AHingeWithNoPointsOnItHasItsOwnChanceForBothAndOnceItHasRolledNoneIsStillToCome()
    {
        var run = Run.Start(Scenario, seed: 1);

        var before = run.Snapshot().Anchors[0];
        run.SimulateTicks(31);
        var after = run.Snapshot().Anchors[0];

        Assert.Equal((null, 0.5, 0.5), (before.RolledOn, before.Probability, before.EarlyProbability));
        Assert.Equal((30, 0.5, null), (after.RolledOn, after.Probability, after.EarlyProbability));
    }

    [Fact]
    public void OnlyAHingeWhosePointsArePricedByTheOddsHasAChanceOnceTheEarlyBonusCounts()
    {
        var withPercentagePoints = Scenario with { Fate = new FateRules(Budget: 12, new PercentagePrice(CostPer10Points: 1)) };

        Assert.Null(Run.Start(Scenario, seed: 1).Snapshot().Anchors[1].EarlyProbability);
        Assert.All(Run.Start(withPercentagePoints, seed: 1).Snapshot().Anchors, a => Assert.Null(a.EarlyProbability));
    }

    /// <summary>On the third day, half of the points from the first come back, rounded down, and all of those placed that day (design §3).</summary>
    [Theory]
    [InlineData(0, +2, 2, 0)]
    [InlineData(+1, 0, 0, 1)]
    [InlineData(-3, 0, 1, 2)]
    [InlineData(+3, +1, 2, 2)]
    public void AnAnchorsSnapshotSaysWhatAWithdrawalWouldReturnAndLoseThatDay(int firstDay, int thirdDay, int refunded, int lost)
    {
        Placement[] placements = [new("turn", firstDay, Tick: 0), new("turn", thirdDay, Tick: 2)];
        var run = Run.Start(Scenario, seed: 1, [.. placements.Where(p => p.Shift != 0)]);
        run.SimulateTicks(2);

        var before = run.Snapshot().Anchors[0];
        run.Withdraw("turn");

        Assert.Equal(new WithdrawalSnapshot(refunded, lost), before.Withdrawal);
        Assert.Equal((refunded, lost), (run.Fate.Refunded, run.Fate.Lost));
        Assert.Null(run.Snapshot().Anchors[0].Withdrawal);
    }

    [Fact]
    public void ThereIsNothingToWithdrawWherePointsHaveYetToBePlacedOrTheHingeHasRolled()
    {
        var run = Run.Start(Scenario, seed: 1, [new Placement("turn", +2, Tick: 3)]);

        var before = run.Snapshot().Anchors[0];
        run.SimulateTicks(3);
        var standing = run.Snapshot().Anchors[0];
        run.SimulateTicks(28);
        var rolled = run.Snapshot().Anchors[0];

        Assert.Equal((null, new WithdrawalSnapshot(Returns: 2, Loses: 0), null), (before.Withdrawal, standing.Withdrawal, rolled.Withdrawal));
    }

    [Fact]
    public void FatesSnapshotHoldsTheOddsPriceAndSaysNothingOfItWithPercentagePoints()
    {
        var withPercentagePoints = Scenario with { Fate = new FateRules(Budget: 12, new PercentagePrice(CostPer10Points: 1)) };
        var returningAQuarter = Scenario with
        {
            Fate = new FateRules(Budget: 12, new OddsPrice(PerPoint: 3, Limit: 2, EarlyDays: 5, EarlyFactor: 1, WithdrawalReturns: 0.25m)),
        };

        Assert.Equal(
            new OddsSnapshot(PerPoint: 2, Limit: 4, EarlyDays: 10, EarlyFactor: 1.5, WithdrawalReturns: 0.5m),
            Run.Start(Scenario, seed: 1).Snapshot().Fate.Odds);
        Assert.Equal(
            new OddsSnapshot(PerPoint: 3, Limit: 2, EarlyDays: 5, EarlyFactor: 1, WithdrawalReturns: 0.25m),
            Run.Start(returningAQuarter, seed: 1).Snapshot().Fate.Odds);
        Assert.Null(Run.Start(withPercentagePoints, seed: 1).Snapshot().Fate.Odds);
    }

    [Fact]
    public void TheJsonHoldsWhatThereIsToSayOfEachAnchorAndOfThePriceAndReadsBackAsItWasWritten()
    {
        var run = Run.Start(Scenario, seed: 1, [new Placement("turn", +2, Tick: 0)]);
        run.SimulateTicks(10);

        var snapshot = run.Snapshot();
        string json = RunJson.Write(snapshot);

        Assert.Equivalent(snapshot, RunJson.ReadSnapshot(json), strict: true);
        Assert.Contains("\"hinge\":true,\"source\":\"a legend of the turn\",\"arc\":\"The road\",\"earlyProbability\":0.88", json, StringComparison.Ordinal);
        Assert.Contains(",\"withdrawal\":{\"returns\":1,\"loses\":1},\"opens\":30}", json, StringComparison.Ordinal);
        Assert.Contains("\"placements\":[],\"source\":\"a legend of the omen\",\"arc\":\"The road\",\"follows\":\"turn\",\"opens\":31}", json, StringComparison.Ordinal);
        Assert.Contains("\"locked\":0,\"odds\":{\"perPoint\":2,\"limit\":4,\"earlyDays\":10,\"earlyFactor\":1.5,\"withdrawalReturns\":0.5}}", json, StringComparison.Ordinal);
    }

    /// <param name="says">What it is: whether it's a hinge, what it follows, and its probability.</param>
    private static string Anchor(string id, string says, string from) =>
        $$"""
        {
          "id": "{{id}}", "name": "The {{id}}", "source": "a legend of the {{id}}", {{says}},
          "preconditions": [ { "kind": "dateWindow", "from": "{{from}}" } ],
          "template": "{date}: {{id}} fires."
        }
        """;
}
