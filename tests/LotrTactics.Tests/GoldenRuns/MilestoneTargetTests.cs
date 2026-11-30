using LotrTactics.Core.Batches;
using LotrTactics.Core.Placements;
using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;

namespace LotrTactics.Tests.GoldenRuns;

/// <summary>
/// The exit checks of milestone 1 that batch runs settle (design §15, ticket 20): over 1,000 seeds of the milestone
/// scenario with no fate placements, the canonical outcome is the most common but never certain, the Ring is lost often
/// enough to matter, and Fate's placements visibly move how runs end. The targets were set on the user's behalf; the
/// numbers they were tuned to, and why, are in docs/m1-tuning.md.
/// </summary>
public class MilestoneTargetTests
{
    private const string Rivendell = "frodo-reaches-rivendell";

    private const string RingLost = "ring-lost";

    private const string Flood = "ford-of-bruinen";

    private const string Weathertop = "weathertop";

    /// <summary>The anchors that tell the story as the books do. The Nine overtaking Frodo at the Ford is not one of them.</summary>
    private static readonly string[] CanonicalAnchors =
        ["black-riders-in-the-shire", "strider-joins-at-bree", Weathertop, "glorfindels-ride", Flood];

    private static readonly SeedRange Seeds = new(First: 1, Count: 1000);

    private static readonly Lazy<BatchReport> AsItStands = new(() => Batch.Complete(Milestone.Scenario, Seeds));

    [Fact]
    public void FrodoReachesRivendellInFiftyFiveToSeventyPercentOfRunsTheMostCommonEndingButNeverCertain()
    {
        var report = AsItStands.Value;

        double rivendell = Share(report, Rivendell);
        Assert.InRange(rivendell, 0.55, 0.70);
        Assert.All(report.Endings.Where(e => e.Ending != Rivendell), e => Assert.True(e.Runs < Runs(report, Rivendell), $"{e.Ending} ended {e.Runs} runs."));
    }

    [Fact]
    public void TheRingIsLostToTheEnemyInFifteenToThirtyPercentOfRuns()
    {
        Assert.InRange(Share(AsItStands.Value, RingLost), 0.15, 0.30);
    }

    [Fact]
    public void TimeRunningOutAndTheEndingRuleTogetherEndAtMostFifteenPercentOfRuns()
    {
        var report = AsItStands.Value;

        int others = report.Endings.Where(e => e.Ending is not (Rivendell or RingLost)).Sum(e => e.Runs);
        Assert.True(others <= Seeds.Count * 0.15, $"Time or the ending rule ended {others} of {Seeds.Count} runs.");
        Assert.Equal(Seeds.Count, report.Endings.Sum(e => e.Runs));
    }

    [Fact]
    public void EveryAnchorTheBooksNeedFiresInMostOfTheRunsWhereItsPreconditionsArise()
    {
        var report = AsItStands.Value;

        foreach (string anchor in CanonicalAnchors)
        {
            var tally = Assert.Single(report.Anchors, a => a.Anchor == anchor);
            Assert.True(tally.Rolled > 0, $"{anchor} never rolled.");
            Assert.True(tally.Fired * 2 > tally.Rolled, $"{anchor} fired in {tally.Fired} of the {tally.Rolled} runs it rolled in.");
        }
    }

    [Fact]
    public void LoweringTheFloodWithinTheFateBudgetRaisesHowOftenTheRingIsLost()
    {
        var lowered = WithPlacement(new Placement(Flood, Shift: -50, Tick: 0));

        double asItStands = Share(AsItStands.Value, RingLost);
        double withoutTheFlood = Share(lowered, RingLost);
        Assert.True(withoutTheFlood >= asItStands + 0.05, $"With the flood lowered, the Ring was lost in {withoutTheFlood:P1} of runs, against {asItStands:P1}.");
    }

    [Fact]
    public void LoweringWeathertopWithinTheFateBudgetLowersHowOftenTheRingIsLost()
    {
        var lowered = WithPlacement(new Placement(Weathertop, Shift: -70, Tick: 0));

        double asItStands = Share(AsItStands.Value, RingLost);
        double withoutWeathertop = Share(lowered, RingLost);
        Assert.True(withoutWeathertop <= asItStands - 0.05, $"With Weathertop lowered, the Ring was lost in {withoutWeathertop:P1} of runs, against {asItStands:P1}.");
    }

    /// <summary>The batch with Fate making <paramref name="placement"/> at the start of every run, paid from the scenario's own budget.</summary>
    private static BatchReport WithPlacement(Placement placement)
    {
        var scenario = Milestone.Scenario;
        Assert.True(scenario.Fate.CostOf(placement.Shift) <= scenario.Fate.Budget, $"The placement costs more than the scenario's fate budget of {scenario.Fate.Budget}.");
        return Batch.Complete(scenario, Seeds, seed => Run.Complete(scenario, seed, [placement]));
    }

    private static int Runs(BatchReport report, string ending) => Assert.Single(report.Endings, e => e.Ending == ending).Runs;

    private static double Share(BatchReport report, string ending) => (double)Runs(report, ending) / report.Seeds.Count;
}
