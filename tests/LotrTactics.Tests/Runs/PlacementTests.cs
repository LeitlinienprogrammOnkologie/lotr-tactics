using System.Globalization;
using LotrTactics.Core.Placements;
using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Scenarios;

namespace LotrTactics.Tests.Runs;

/// <summary>
/// Fate's placements (design §3): fate points put on an anchor to shift its probability, from the scenario's fate
/// budget, that can be withdrawn for a refund until the anchor rolls. The scenarios are on
/// <see cref="TestScenario.TravelMap"/>: the walker reaches the loner at Dunmere on 25 September (tick 2), where the
/// anchor "meeting" rolls, and the run goes on until 30 October 3018 (tick 37).
/// </summary>
public class PlacementTests
{
    /// <summary>Both the walker and the loner are at Dunmere, which happens on tick 2.</summary>
    private const string WalkerMeetsLoner =
        """{ "kind": "atPlace", "characters": ["walker", "loner"], "place": "dunmere" }""";

    [Theory]
    [InlineData(0.5, +30, 0.8)]
    [InlineData(0.5, -20, 0.3)]
    [InlineData(0.85, +30, 1.0)]
    [InlineData(0.1, -20, 0.0)]
    public void APlacementMadeBeforeItsAnchorRollsShiftsTheProbabilityItRollsAt(double probability, int shift, double rolledAt)
    {
        var scenario = Scenario(Anchor("meeting", probability, WalkerMeetsLoner));

        var run = Run.Complete(scenario, seed: 1, [new Placement("meeting", shift, Tick: 1)]);

        Assert.Equal(rolledAt, Assert.Single(run.AnchorRolls).Probability);
    }

    [Theory]
    [InlineData(0, true)]
    [InlineData(2, true)]
    [InlineData(3, false)]
    [InlineData(20, false)]
    public void APlacementMadeByTheTickItsAnchorRollsIsSpentOnTheRollButOneMadeAfterHasNoEffectAndCostsNothing(int tick, bool beforeTheRoll)
    {
        var scenario = Scenario(Anchor("meeting", 0.5, WalkerMeetsLoner));

        var run = Run.Complete(scenario, seed: 1, [new Placement("meeting", +30, tick)]);

        Assert.Equal(beforeTheRoll ? 0.8 : 0.5, Assert.Single(run.AnchorRolls).Probability);
        var placement = Assert.Single(run.Fate.Placements);
        Assert.Equal(new Placement("meeting", +30, tick), placement.Placement);
        Assert.Equal(3, placement.Cost);
        Assert.Equal(beforeTheRoll ? PlacementState.Spent : PlacementState.TooLate, placement.State);
        Assert.Equal(beforeTheRoll ? 2 : null, placement.SettledOn);
        Assert.Equal((Budget: 12m, Spent: beforeTheRoll ? 3m : 0m, Refunded: 0m, Locked: 0m), Account(run));
    }

    [Fact]
    public void APlacementMadeAfterTheRunEndsIsTooLateToo()
    {
        var run = Run.Complete(Scenario(Anchor("meeting", 0.5, WalkerMeetsLoner)), seed: 1, [new Placement("meeting", +30, Tick: 38)]);

        Assert.Equal(37, run.Tick);
        Assert.Equal(PlacementState.TooLate, Assert.Single(run.Fate.Placements).State);
        Assert.Equal((Budget: 12m, Spent: 0m, Refunded: 0m, Locked: 0m), Account(run));
    }

    [Theory]
    [InlineData(1, true)]
    [InlineData(2, true)]
    [InlineData(3, false)]
    public void WithdrawingAPlacementBeforeItsAnchorRollsRefundsItButAfterTheRollItIsSpent(int tick, bool beforeTheRoll)
    {
        var scenario = Scenario(Anchor("meeting", 0.5, WalkerMeetsLoner));

        var run = Run.Complete(scenario, seed: 1, [new Placement("meeting", +30, Tick: 0), new Withdrawal("meeting", tick)]);

        Assert.Equal(beforeTheRoll ? 0.5 : 0.8, Assert.Single(run.AnchorRolls).Probability);
        var placement = Assert.Single(run.Fate.Placements);
        Assert.Equal(beforeTheRoll ? PlacementState.Refunded : PlacementState.Spent, placement.State);
        Assert.Equal(beforeTheRoll ? tick : 2, placement.SettledOn);
        Assert.Equal((Budget: 12m, Spent: beforeTheRoll ? 0m : 3m, Refunded: beforeTheRoll ? 3m : 0m, Locked: 0m), Account(run));
    }

    [Fact]
    public void AWithdrawalTakesBackEveryPlacementStandingOnTheAnchorAndRefundedPointsCanBePlacedAgain()
    {
        var scenario = Scenario(budget: 5, Anchor("meeting", 0.5, WalkerMeetsLoner));

        var run = Run.Complete(
            scenario,
            seed: 1,
            [
                new Placement("meeting", +20, Tick: 0),
                new Placement("meeting", +30, Tick: 0),
                new Withdrawal("meeting", Tick: 1),
                new Placement("meeting", -40, Tick: 1),
            ]);

        Assert.Equal(0.1, Assert.Single(run.AnchorRolls).Probability, precision: 10);
        Assert.Equal(
            [(+20, PlacementState.Refunded, 1), (+30, PlacementState.Refunded, 1), (-40, PlacementState.Spent, (int?)2)],
            run.Fate.Placements.Select(p => (p.Placement.Shift, p.State, p.SettledOn)));
        Assert.Equal((Budget: 5m, Spent: 4m, Refunded: 5m, Locked: 0m), Account(run));
        Assert.Equal(1, run.Fate.Free);
    }

    [Fact]
    public void APlacementOnAnAnchorThatNeverRollsStaysLocked()
    {
        const string walkerAtColdwell = """{ "kind": "atPlace", "characters": ["walker"], "place": "coldwell" }""";
        var scenario = Scenario(Anchor("meeting", 0.5, WalkerMeetsLoner), Anchor("detour", 0.5, walkerAtColdwell));

        var run = Run.Complete(scenario, seed: 1, [new Placement("detour", +20, Tick: 0), new Placement("meeting", -10, Tick: 0)]);

        Assert.Equal("deadline", run.EndedBy);
        Assert.Equal("meeting", Assert.Single(run.AnchorRolls).Anchor);
        Assert.Equal([PlacementState.Locked, PlacementState.Spent], run.Fate.Placements.Select(p => p.State));
        Assert.Equal((Budget: 12m, Spent: 1m, Refunded: 0m, Locked: 2m), Account(run));
        Assert.Equal(9, run.Fate.Free);
    }

    [Fact]
    public void APlacementOverTheFateBudgetIsRejectedWithWhatItCostsAndWhatIsFree()
    {
        var scenario = Scenario(budget: 5, Anchor("meeting", 0.5, WalkerMeetsLoner), Anchor("detour", 0.5, WalkerMeetsLoner));

        var e = Assert.Throws<FateException>(() => Run.Start(
            scenario,
            seed: 1,
            [new Placement("meeting", +20, Tick: 0), new Placement("detour", -40, Tick: 1)]));

        Assert.Equal(
            "The placement of -40 percentage points on 'detour' on tick 1 costs 4 fate points, but only 3 of the fate budget of 5 are free then.",
            e.Message);
    }

    [Fact]
    public void ABudgetCheckCountsEveryWithdrawalAsARefund()
    {
        var scenario = Scenario(budget: 3, Anchor("meeting", 0.5, WalkerMeetsLoner), Anchor("detour", 0.5, WalkerMeetsLoner));
        FateInput[] withinBudget = [new Placement("meeting", +30, Tick: 0), new Withdrawal("meeting", Tick: 1), new Placement("detour", +30, Tick: 1)];
        FateInput[] overBudget = [new Placement("meeting", +30, Tick: 0), new Placement("detour", +30, Tick: 1), new Withdrawal("meeting", Tick: 1)];

        Run.Start(scenario, seed: 1, withinBudget);
        Assert.Throws<FateException>(() => Run.Start(scenario, seed: 1, overBudget));
    }

    [Fact]
    public void APlacementCountingOnAWithdrawalThatCameAfterItsAnchorRolledIsTooLateForThePoints()
    {
        var scenario = Scenario(budget: 3, Anchor("meeting", 0.5, WalkerMeetsLoner), Anchor("later", 0.5, """{ "kind": "dateWindow", "from": "1 October 3018" }"""));

        var run = Run.Complete(
            scenario,
            seed: 1,
            [new Placement("meeting", +30, Tick: 0), new Withdrawal("meeting", Tick: 3), new Placement("later", +30, Tick: 3)]);

        Assert.Equal([0.8, 0.5], run.AnchorRolls.Select(r => r.Probability));
        Assert.Equal([PlacementState.Spent, PlacementState.OverBudget], run.Fate.Placements.Select(p => p.State));
        Assert.Equal((Budget: 3m, Spent: 3m, Refunded: 0m, Locked: 0m), Account(run));
    }

    [Theory]
    [InlineData("detour", +20, 0, "'detour' is not one of the scenario's anchors")]
    [InlineData("meeting", 0, 0, "by 1 to 100 percentage points")]
    [InlineData("meeting", -110, 0, "by 1 to 100 percentage points")]
    [InlineData("meeting", +20, -1, "tick -1")]
    public void APlacementThatIsNotOnAnAnchorByAShiftOfUpTo100PercentagePointsOnATickIsRejected(string anchor, int shift, int tick, string problem)
    {
        var scenario = Scenario(Anchor("meeting", 0.5, WalkerMeetsLoner));

        var e = Assert.Throws<FateException>(() => Run.Start(scenario, seed: 1, [new Placement(anchor, shift, tick)]));

        Assert.Contains(problem, e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AWithdrawalWithNoPlacementStandingOnItsAnchorIsRejected()
    {
        var scenario = Scenario(Anchor("meeting", 0.5, WalkerMeetsLoner));

        var e = Assert.Throws<FateException>(() => Run.Start(
            scenario,
            seed: 1,
            [new Withdrawal("meeting", Tick: 0), new Placement("meeting", +20, Tick: 0)]));

        Assert.Equal("The withdrawal from 'meeting' on tick 0 finds no placement standing on it.", e.Message);
    }

    [Fact]
    public void AScenarioWithoutAFateBudgetTakesNoPlacements()
    {
        var scenario = TestScenario.Load(
            TestScenario.WithAnchors(TestScenario.TravelJson(walkerGoes: "dunmere", withLoner: true), Anchor("meeting", 0.5, WalkerMeetsLoner)),
            TestScenario.TravelMap);

        var e = Assert.Throws<FateException>(() => Run.Start(scenario, seed: 1, [new Placement("meeting", +10, Tick: 0)]));

        Assert.Contains("gives Fate no points", e.Message, StringComparison.Ordinal);
    }

    private static (decimal Budget, decimal Spent, decimal Refunded, decimal Locked) Account(Run run) =>
        (run.Fate.Budget, run.Fate.Spent, run.Fate.Refunded, run.Fate.Locked);

    private static string Anchor(string id, double probability, string preconditions) =>
        $$"""
        {
          "id": "{{id}}",
          "name": "The {{id}}",
          "probability": {{probability.ToString(CultureInfo.InvariantCulture)}},
          "preconditions": [ {{preconditions}} ],
          "template": "{date}: {{id}} fires."
        }
        """;

    /// <summary>
    /// A scenario on the travel map in which the walker goes to Dunmere, where the loner waits, with
    /// <paramref name="anchors"/> and a fate budget of <paramref name="budget"/> points at 1 point per 10 percentage
    /// points. It runs until 30 October 3018.
    /// </summary>
    private static Scenario Scenario(params string[] anchors) => Scenario(budget: 12, anchors);

    private static Scenario Scenario(decimal budget, params string[] anchors)
    {
        string fate = $$"""{ "budget": {{budget.ToString(CultureInfo.InvariantCulture)}}, "costPer10Points": 1 }""";
        string json = TestScenario.WithAnchors(TestScenario.TravelJson(walkerGoes: "dunmere", withLoner: true), anchors)
            .Replace("\"endConditions\": [", $"\"fate\": {fate},\n  \"endConditions\": [", StringComparison.Ordinal);
        return TestScenario.Load(json, TestScenario.TravelMap);
    }
}
