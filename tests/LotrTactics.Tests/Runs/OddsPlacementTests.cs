using System.Globalization;
using LotrTactics.Core.Placements;
using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;
using LotrTactics.Core.Snapshots;
using LotrTactics.Tests.Scenarios;

namespace LotrTactics.Tests.Runs;

/// <summary>
/// Fate's placements where the scenario prices them by the odds (design §3, ADR-0010): whole points on a hinge, for or
/// against, each of which doubles or halves its odds. The scenarios start on 23 September 3018 (tick 0) and end on 30
/// October (tick 37). Their budget is 12, the limit 4, and points that have stood 30 days count one and a half times.
/// </summary>
public class OddsPlacementTests
{
    /// <summary>Tick 30, so points placed on tick 0 are early when a hinge rolls then, and any placed later are not.</summary>
    private const string Tick30 = "23 October 3018";

    /// <summary>
    /// Worked by hand from ADR-0010's rule. At 2% the odds are 1 to 49, so four points make them 16 to 49, and early ones 64
    /// to 49: the 25% and 57% it names. At 99% a point against takes about one percentage point, and one for it adds half of one.
    /// </summary>
    [Theory]
    [InlineData(0.02, +4, 0.246154, 0.566372)]
    [InlineData(0.02, +1, 0.039216, 0.054573)]
    [InlineData(0.02, -1, 0.010101, 0.007164)]
    [InlineData(0.5, +1, 0.666667, 0.738796)]
    [InlineData(0.5, -1, 0.333333, 0.261204)]
    [InlineData(0.8, +1, 0.888889, 0.918790)]
    [InlineData(0.8, -1, 0.666667, 0.585786)]
    [InlineData(0.99, +1, 0.994975, 0.996441)]
    [InlineData(0.99, -1, 0.980198, 0.972224)]
    [InlineData(0.99, -4, 0.860870, 0.607362)]
    public void EachPointDoublesOrHalvesTheOddsItsHingeRollsAtAndCountsOneAndAHalfTimesIfItStoodEarly(
        double probability, int points, double late, double early)
    {
        var scenario = Scenario(Hinge("turn", probability, Tick30));

        Assert.Equal(late, RolledAt(scenario, new Placement("turn", points, Tick: 1)), tolerance: 0.000001);
        Assert.Equal(early, RolledAt(scenario, new Placement("turn", points, Tick: 0)), tolerance: 0.000001);
    }

    [Fact]
    public void EachPlacementCountsByItsOwnAge()
    {
        // One early point (1.5) and two late ones (2) on an even chance: 2 to the power of 3.5, or about 11.3, to 1.
        double rolledAt = RolledAt(
            Scenario(Hinge("turn", 0.5, Tick30)), new Placement("turn", +1, Tick: 0), new Placement("turn", +2, Tick: 12));

        Assert.Equal(0.918790, rolledAt, tolerance: 0.000001);
    }

    /// <summary>Each refused on tick 1 of a run with a hinge "turn", with a point for it since tick 0, and an anchor "omen" that isn't one.</summary>
    [Theory]
    [InlineData("omen", +1, "The placement of +1 point on 'omen' on tick 1: 'omen' is not a hinge, and this scenario's fate points go only on hinges.")]
    [InlineData("turn", 0, "The placement of +0 points on 'turn' on tick 1: a placement is 1 to 4 points, for or against.")]
    [InlineData("turn", +5, "The placement of +5 points on 'turn' on tick 1: a placement is 1 to 4 points, for or against.")]
    [InlineData("turn", -5, "The placement of -5 points on 'turn' on tick 1: a placement is 1 to 4 points, for or against.")]
    [InlineData("turn", int.MinValue, "The placement of -2147483648 points on 'turn' on tick 1: a placement is 1 to 4 points, for or against.")]
    [InlineData("turn", +4, "The placement of +4 points on 'turn' on tick 1 would make 5 points there, but at most 4 can stand on one hinge.")]
    [InlineData("turn", -2, "The placement of -2 points on 'turn' on tick 1 cannot join the +1 standing there, because points for and against never stand on one hinge together. Withdraw those first.")]
    public void APlacementTheOddsPriceDoesNotAllowIsRefusedAtTheStartAndLiveWithTheReason(string anchor, int points, string reason)
    {
        var scenario = Scenario(Hinge("turn", 0.5, Tick30), Anchor("omen", 0.5, Tick30, hinge: false));
        Placement first = new("turn", +1, Tick: 0);
        Placement refused = new(anchor, points, Tick: 1);
        var run = Run.Start(scenario, seed: 1, [first]);
        run.SimulateTick();

        var live = Assert.Throws<FateException>(() => run.Place(anchor, points));
        var atTheStart = Assert.Throws<FateException>(() => Run.Start(scenario, seed: 1, [first, refused]));

        Assert.Equal((reason, reason), (live.Message, atTheStart.Message));
        Assert.Equal([first], run.FateInputs);
        Assert.Equal([new PlacementRecord(first, Cost: 1, PlacementState.Standing)], run.Fate.Placements);
    }

    [Theory]
    [InlineData(+1, 0.984615, 0.058824)]
    [InlineData(-1, 0.015385, 0.941176)]
    public void TheLimitCountsThePointsPlacedBeforeTheEarlyBonusAndOnlyThoseThatStand(int sign, double fourEarly, double fourLateTheOtherWay)
    {
        // Four early points on "other" are the most it can hold, and count as six: 64 to 1. Those on "turn" are withdrawn, so
        // four can stand there again, the other way: 16 to 1.
        var scenario = Scenario(Hinge("other", 0.5, Tick30), Hinge("turn", 0.5, Tick30));
        FateInput[] four = [new Placement("other", 4 * sign, Tick: 0), new Placement("turn", 3 * sign, Tick: 0), new Placement("turn", 1 * sign, Tick: 0)];

        var run = Run.Complete(scenario, seed: 1, [.. four, new Withdrawal("turn", Tick: 0), new Placement("turn", -4 * sign, Tick: 1)]);

        Assert.Equal(fourEarly, run.AnchorRolls[0].Probability, tolerance: 0.000001);
        Assert.Equal(fourLateTheOtherWay, run.AnchorRolls[1].Probability, tolerance: 0.000001);
        var e = Assert.Throws<FateException>(() => Run.Start(scenario, seed: 1, [.. four, new Placement("turn", 1 * sign, Tick: 20)]));
        Assert.Contains("would make 5 points there", e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void APlacementMadeLiveIsRefusedIfOneGivenForALaterTickCouldNotJoinIt()
    {
        var run = Run.Start(Scenario(Hinge("turn", 0.5, Tick30)), seed: 1, [new Placement("turn", +3, Tick: 10)]);

        var pastTheLimit = Assert.Throws<FateException>(() => run.Place("turn", +2));
        var theOtherWay = Assert.Throws<FateException>(() => run.Place("turn", -1));
        run.Place("turn", +1);

        Assert.Equal(
            "The placement of +2 points on 'turn' on tick 0 cannot be taken, because Fate's inputs could not be replayed with it: " +
            "The placement of +3 points on 'turn' on tick 10 would make 5 points there, but at most 4 can stand on one hinge.",
            pastTheLimit.Message);
        Assert.Contains(
            "The placement of +3 points on 'turn' on tick 10 cannot join the -1 standing there", theOtherWay.Message, StringComparison.Ordinal);
        Assert.Equal([1, 3], run.Fate.Placements.Select(p => p.Placement.Shift));
    }

    [Fact]
    public void APlacementCostsItsPointsWhicheverWayTheyGo()
    {
        var scenario = Scenario(budget: 5, Hinge("turn", 0.5, Tick30), Hinge("never", 0.5, "1 December 3018"));

        var run = Run.Complete(
            scenario, seed: 1, [new Placement("turn", -3, Tick: 0), new Placement("never", +1, Tick: 2), new Placement("turn", -1, Tick: 31)]);
        var e = Assert.Throws<FateException>(
            () => Run.Start(scenario, seed: 1, [new Placement("turn", -4, Tick: 0), new Placement("never", +2, Tick: 2)]));

        Assert.Equal(
            [(3m, PlacementState.Spent), (1m, PlacementState.Locked), (1m, PlacementState.TooLate)],
            run.Fate.Placements.Select(p => (p.Cost, p.State)));
        Assert.Equal((3m, 1m, 1m), (run.Fate.Spent, run.Fate.Locked, run.Fate.Free));
        Assert.Equal("The placement of +2 points on 'never' on tick 2 costs 2 fate points, but only 1 of the fate budget of 5 are free then.", e.Message);
    }

    /// <summary>
    /// Points placed on ticks 0, 2 and 5, and withdrawn on tick 5, where the scenario's withdrawals return half. Those placed
    /// that day come back in full, and of the others together half does, rounded down (design §3): a single point is lost, two
    /// return one, and three lose two.
    /// </summary>
    [Theory]
    [InlineData(new[] { 0, 0, 4 }, 4, 0)]
    [InlineData(new[] { 1, 0, 0 }, 0, 1)]
    [InlineData(new[] { 2, 0, 0 }, 1, 1)]
    [InlineData(new[] { 1, 1, 0 }, 1, 1)]
    [InlineData(new[] { 3, 0, 0 }, 1, 2)]
    [InlineData(new[] { 1, 2, 0 }, 1, 2)]
    [InlineData(new[] { 1, 0, 1 }, 1, 1)]
    [InlineData(new[] { 1, 1, 2 }, 3, 1)]
    [InlineData(new[] { -1, -2, -1 }, 2, 2)]
    public void AWithdrawalReturnsThePointsPlacedThatDayAndHalfOfTheRestRoundedDownOverAllOfThemTogether(
        int[] placedOnTicks0And2And5, int refunded, int lost)
    {
        int[] ticks = [0, 2, 5];
        var placements = placedOnTicks0And2And5.Zip(ticks, (points, tick) => new Placement("turn", points, tick)).Where(p => p.Shift != 0);

        var run = Run.Complete(Scenario(Hinge("turn", 0.5, Tick30)), seed: 1, [.. placements, new Withdrawal("turn", Tick: 5)]);

        Assert.Equal((refunded, lost, 12m - lost), (run.Fate.Refunded, run.Fate.Lost, run.Fate.Free));
        Assert.All(run.Fate.Placements, p => Assert.Equal((PlacementState.Refunded, (int?)5), (p.State, p.SettledOn)));
        Assert.Equal(lost, run.Fate.Placements.Sum(p => p.Lost));
        Assert.Equal(0.5, Assert.Single(run.AnchorRolls).Probability);
    }

    /// <summary>
    /// As above, where the scenario's withdrawals return another share of the points placed before the day (design §3). Three
    /// of them, at three quarters, return 2.25, rounded down to 2, and four at a quarter return 1. Those placed that day still
    /// come back in full, even where none of the others do.
    /// </summary>
    [Theory]
    [InlineData("0", new[] { 3, 0, 0 }, 0, 3)]
    [InlineData("0", new[] { 1, 1, 2 }, 2, 2)]
    [InlineData("1", new[] { 3, 0, 0 }, 3, 0)]
    [InlineData("1", new[] { 1, 1, 2 }, 4, 0)]
    [InlineData("0.75", new[] { 1, 0, 0 }, 0, 1)]
    [InlineData("0.75", new[] { 3, 0, 0 }, 2, 1)]
    [InlineData("0.75", new[] { 2, 2, 0 }, 3, 1)]
    [InlineData("0.75", new[] { 1, 1, 2 }, 3, 1)]
    [InlineData("0.25", new[] { 3, 0, 0 }, 0, 3)]
    [InlineData("0.25", new[] { -2, -2, 0 }, 1, 3)]
    public void AWithdrawalReturnsThePointsPlacedThatDayAndOfTheRestTheShareTheScenarioGivesRoundedDown(
        string returns, int[] placedOnTicks0And2And5, int refunded, int lost)
    {
        int[] ticks = [0, 2, 5];
        var placements = placedOnTicks0And2And5.Zip(ticks, (points, tick) => new Placement("turn", points, tick)).Where(p => p.Shift != 0);

        var run = Run.Complete(ScenarioReturning(returns, Hinge("turn", 0.5, Tick30)), seed: 1, [.. placements, new Withdrawal("turn", Tick: 5)]);

        Assert.Equal((refunded, lost, 12m - lost), (run.Fate.Refunded, run.Fate.Lost, run.Fate.Free));
        Assert.Equal(lost, run.Fate.Placements.Sum(p => p.Lost));
    }

    /// <summary>
    /// 57 hundredths of 100 points is 57, where a share in binary floating point would make it 56.99999999999999 and lose one
    /// more. The scenario's budget and limit are raised to 100 for it.
    /// </summary>
    [Fact]
    public void TheShareIsTakenExactlyAsTheScenarioWritesIt()
    {
        var scenario = Scenario(Hinge("turn", 0.5, Tick30)) with
        {
            Fate = new FateRules(Budget: 100, new OddsPrice(PerPoint: 2, Limit: 100, EarlyDays: 30, EarlyFactor: 1.5, WithdrawalReturns: 0.57m)),
        };

        var run = Run.Complete(scenario, seed: 1, [new Placement("turn", +100, Tick: 0), new Withdrawal("turn", Tick: 5)]);

        Assert.Equal((57m, 43m), (run.Fate.Refunded, run.Fate.Lost));
    }

    [Fact]
    public void LostPointsCannotBePlacedAgainWhetherTheWithdrawalWasGivenAtTheStartOrMadeLive()
    {
        // Of the budget of 4, three points stood from tick 0, so one of them comes back on tick 2 and two are lost.
        var scenario = Scenario(budget: 4, Hinge("turn", 0.5, Tick30), Hinge("other", 0.5, Tick30));
        FateInput[] withdrawn = [new Placement("turn", -3, Tick: 0), new Withdrawal("turn", Tick: 2)];
        const string reason = "The placement of +3 points on 'other' on tick 2 costs 3 fate points, but only 2 of the fate budget of 4 are free then.";
        var run = Run.Start(scenario, seed: 1, [withdrawn[0]]);
        run.SimulateTicks(2);
        run.Withdraw("turn");

        var atTheStart = Assert.Throws<FateException>(() => Run.Start(scenario, seed: 1, [.. withdrawn, new Placement("other", +3, Tick: 2)]));
        var live = Assert.Throws<FateException>(() => run.Place("other", +3));
        run.Place("other", +2);

        Assert.Equal((reason, reason), (atTheStart.Message, live.Message));
        Assert.Equal((2m, 1m, 0m), (run.Fate.Lost, run.Fate.Refunded, run.Fate.Free));
        Assert.Equal([.. withdrawn, new Placement("other", +2, Tick: 2)], run.FateInputs);
    }

    [Fact]
    public void AWithdrawalMadeLiveIsRefusedIfWhatItLosesLeavesTooLittleForAPlacementGivenForALaterTick()
    {
        // Given alone, the withdrawal on tick 5 takes back two old points and loses one, so the four for the other hinge are
        // there. With one made live on tick 1 as well, each of the two points is lost on its own.
        var scenario = Scenario(budget: 5, Hinge("turn", 0.5, Tick30), Hinge("other", 0.5, Tick30));
        FateInput[] given =
        [
            new Placement("turn", +1, Tick: 0),
            new Placement("turn", +1, Tick: 2),
            new Withdrawal("turn", Tick: 5),
            new Placement("other", +4, Tick: 5),
        ];
        var run = Run.Start(scenario, seed: 1, given);
        run.SimulateTick();

        var e = Assert.Throws<FateException>(() => run.Withdraw("turn"));

        Assert.Equal(
            "The withdrawal from 'turn' on tick 1 cannot be taken, because Fate's inputs could not be replayed with it: " +
            "The placement of +4 points on 'other' on tick 5 costs 4 fate points, but only 3 of the fate budget of 5 are free then.",
            e.Message);
        Assert.Equal(given, run.FateInputs);
        Assert.Equal(0, run.Fate.Lost);
    }

    [Fact]
    public void AWithdrawalAfterItsHingeHasRolledLosesNothingMoreAndPointsOnAHingeThatNeverRollsStayLocked()
    {
        var scenario = Scenario(Hinge("turn", 0.5, Tick30), Hinge("never", 0.5, "1 December 3018"));

        var run = Run.Complete(
            scenario, seed: 1, [new Placement("turn", +2, Tick: 0), new Placement("never", +3, Tick: 0), new Withdrawal("turn", Tick: 31)]);

        Assert.Equal([PlacementState.Spent, PlacementState.Locked], run.Fate.Placements.Select(p => p.State));
        Assert.Equal((2m, 0m, 0m, 3m, 7m), (run.Fate.Spent, run.Fate.Refunded, run.Fate.Lost, run.Fate.Locked, run.Fate.Free));
    }

    [Fact]
    public void TheSnapshotSaysWhatWithdrawalsLostOnceOneHasLostAPointAndReadsBackAsItWasWritten()
    {
        var run = Run.Start(Scenario(Hinge("turn", 0.5, Tick30)), seed: 1, [new Placement("turn", +3, Tick: 0)]);
        run.SimulateTick();

        var before = run.Snapshot();
        run.Withdraw("turn");
        var after = run.Snapshot();

        Assert.Equal((0m, 0m), (before.Fate.Lost, before.Anchors[0].Placements[0].Lost));
        Assert.DoesNotContain("\"lost\"", RunJson.Write(before), StringComparison.Ordinal);
        Assert.Equal(new FateSnapshot(Budget: 12, Free: 10, Spent: 0, Refunded: 1, Locked: 0) { Lost = 2, Odds = before.Fate.Odds }, after.Fate);
        Assert.Equal([new PlacementSnapshot(Shift: +3, Tick: 0, Cost: 3, PlacementState.Refunded, SettledOn: 1) { Lost = 2 }], after.Anchors[0].Placements);
        Assert.Equivalent(after, RunJson.ReadSnapshot(RunJson.Write(after)), strict: true);
    }

    [Fact]
    public void TheSnapshotGivesAHingesChanceAsItWouldRollThatDay()
    {
        var run = Run.Start(Scenario(Hinge("turn", 0.5, "25 October 3018")), seed: 1, [new Placement("turn", +1, Tick: 0)]);

        run.SimulateTicks(29);
        double dayBefore = Assert.Single(run.Snapshot().Anchors).Probability;
        run.SimulateTick();
        double early = Assert.Single(run.Snapshot().Anchors).Probability;

        Assert.Equal((0.666667, 0.738796), (Math.Round(dayBefore, 6), Math.Round(early, 6)));
    }

    /// <summary>
    /// The doubles nearest to the exact values, worked out to 40 digits apart from the core: 64/113, and the odds of 4 to 1
    /// halved one and a half times.
    /// </summary>
    [Theory]
    [InlineData(0.02, +4, 0.5663716814159292)]
    [InlineData(0.8, -1, 0.585786437626905)]
    public void TheProbabilityIsRightToTheLastBit(double probability, int points, double rolledAt) =>
        Assert.Equal(rolledAt, RolledAt(Scenario(Hinge("turn", probability, Tick30)), new Placement("turn", points, Tick: 0)));

    /// <summary>No scenario would have such a price, but its hinges would still roll at a probability.</summary>
    [Theory]
    [InlineData(+4, 1)]
    [InlineData(-4, 0)]
    public void OddsTooLargeOrTooSmallForANumberAreCertainty(int points, double rolledAt)
    {
        var scenario = Scenario(Hinge("turn", 0.5, Tick30)) with { Fate = new FateRules(Budget: 12, new OddsPrice(PerPoint: 1e200, Limit: 4, EarlyDays: 30, EarlyFactor: 1.5, WithdrawalReturns: 0.5m)) };

        Assert.Equal(rolledAt, RolledAt(scenario, new Placement("turn", points, Tick: 0)));
    }

    /// <summary>The probability the scenario's one anchor rolls at, with <paramref name="placements"/>.</summary>
    private static double RolledAt(Scenario scenario, params FateInput[] placements) =>
        Assert.Single(Run.Complete(scenario, seed: 1, placements).AnchorRolls).Probability;

    private static string Hinge(string id, double probability, string rollsOn) => Anchor(id, probability, rollsOn, hinge: true);

    private static string Anchor(string id, double probability, string rollsOn, bool hinge) =>
        $$"""
        {
          "id": "{{id}}", "name": "The {{id}}", "hinge": {{(hinge ? "true" : "false")}}, "source": "a legend of the {{id}}",
          "probability": {{probability.ToString(CultureInfo.InvariantCulture)}},
          "preconditions": [ { "kind": "dateWindow", "from": "{{rollsOn}}" } ],
          "template": "{date}: {{id}} fires."
        }
        """;

    private static Scenario Scenario(params string[] anchors) => Scenario(budget: 12, anchors);

    private static Scenario Scenario(int budget, params string[] anchors) => Scenario(budget, returns: "0.5", anchors);

    /// <summary>A scenario whose withdrawals return <paramref name="returns"/> of the points placed before the day.</summary>
    private static Scenario ScenarioReturning(string returns, params string[] anchors) => Scenario(budget: 12, returns, anchors);

    private static Scenario Scenario(int budget, string returns, string[] anchors) =>
        TestScenario.Load(TestScenario.Replace(
            TestScenario.WithAnchors(TestScenario.Json("23 September 3018", "30 October 3018"), anchors),
            "\"endConditions\": [",
            $$"""
            "fate": { "budget": {{budget}}, "odds": { "perPoint": 2, "limit": 4, "early": { "days": 30, "factor": 1.5 }, "withdrawal": { "returns": {{returns}} } } },
              "endConditions": [
            """));
}
