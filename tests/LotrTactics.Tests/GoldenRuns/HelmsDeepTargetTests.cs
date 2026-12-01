using LotrTactics.Core.Batches;
using LotrTactics.Core.Placements;
using LotrTactics.Core.Runs;

namespace LotrTactics.Tests.GoldenRuns;

/// <summary>
/// The exit checks of milestone 2 that batch runs settle (design §15, ticket 16): over seeds 1 to 1,000 and again over
/// seeds 1,001 to 2,000 of the Helm's Deep scenario with no fate placements, the Hornburg holding, the books' outcome, is
/// the most common ending but never certain, it falls often enough to matter, few runs are left undecided, and Fate's
/// placements on the Huorns and the dawn arrival visibly move how runs end. The user agreed the targets on 1 December
/// 2026; the numbers they were tuned to, and why, are in docs/m2-tuning.md.
/// </summary>
public class HelmsDeepTargetTests
{
    private const string Holds = "hornburg-holds";

    private const string Falls = "hornburg-falls";

    private const string HuornsGather = "huorns-gather";

    private const string DawnArrival = "dawn-at-the-hornburg";

    private static readonly SeedRange Seeds = new(First: 1, Count: 1000);

    private static readonly SeedRange OtherSeeds = new(First: 1001, Count: 1000);

    private static readonly Lazy<BatchReport> AsItStands = new(() => Batch.Complete(HelmsDeep.Scenario, Seeds));

    private static readonly Lazy<BatchReport> AsItStandsOnOtherSeeds = new(() => Batch.Complete(HelmsDeep.Scenario, OtherSeeds));

    public static TheoryData<int> SeedRanges => new() { 1, 1001 };

    [Theory]
    [MemberData(nameof(SeedRanges))]
    public void TheHornburgHoldsInSixtyToSeventyFivePercentOfRunsTheMostCommonEndingButNeverCertain(int firstSeed)
    {
        var report = ReportFrom(firstSeed);

        Assert.InRange(Share(report, Holds), 0.60, 0.75);
        Assert.All(report.Endings.Where(e => e.Ending != Holds), e => Assert.True(e.Runs < Runs(report, Holds), $"{e.Ending} ended {e.Runs} runs."));
    }

    [Theory]
    [MemberData(nameof(SeedRanges))]
    public void TheHornburgFallsInTwentyToThirtyFivePercentOfRuns(int firstSeed)
    {
        Assert.InRange(Share(ReportFrom(firstSeed), Falls), 0.20, 0.35);
    }

    [Theory]
    [MemberData(nameof(SeedRanges))]
    public void TimeRunningOutAndTheEndingRuleTogetherEndAtMostFifteenPercentOfRuns(int firstSeed)
    {
        var report = ReportFrom(firstSeed);

        int others = report.Endings.Where(e => e.Ending is not (Holds or Falls)).Sum(e => e.Runs);
        Assert.True(others <= report.Seeds.Count * 0.15, $"Time or the ending rule ended {others} of {report.Seeds.Count} runs.");
        Assert.Equal(report.Seeds.Count, report.Endings.Sum(e => e.Runs));
    }

    [Fact]
    public void LoweringTheDawnArrivalWithinTheFateBudgetRaisesHowOftenTheHornburgFalls()
    {
        // Without help at dawn Isengard's army is never caught between the walls and the ridge, and the siege goes its way.
        var lowered = WithPlacement(new Placement(DawnArrival, Shift: -50, Tick: 0));

        double asItStands = Share(AsItStands.Value, Falls);
        double withoutHelp = Share(lowered, Falls);
        Assert.True(withoutHelp >= asItStands + 0.20, $"With the dawn arrival lowered, the Hornburg fell in {withoutHelp:P1} of runs, against {asItStands:P1}.");
    }

    [Fact]
    public void LoweringTheHuornsWithinTheFateBudgetLowersHowOftenTheHornburgHolds()
    {
        // Without the Huorns no one swallows Isengard's army, so help at dawn only draws the siege out.
        var lowered = WithPlacement(new Placement(HuornsGather, Shift: -50, Tick: 0));

        double asItStands = Share(AsItStands.Value, Holds);
        double withoutTheHuorns = Share(lowered, Holds);
        Assert.True(withoutTheHuorns <= asItStands - 0.20, $"With the Huorns lowered, the Hornburg held in {withoutTheHuorns:P1} of runs, against {asItStands:P1}.");
    }

    private static BatchReport ReportFrom(int firstSeed) => firstSeed == 1 ? AsItStands.Value : AsItStandsOnOtherSeeds.Value;

    /// <summary>The batch with Fate making <paramref name="placement"/> at the start of every run, paid from the scenario's own budget.</summary>
    private static BatchReport WithPlacement(Placement placement)
    {
        var scenario = HelmsDeep.Scenario;
        Assert.True(scenario.Fate.CostOf(placement.Shift) <= scenario.Fate.Budget, $"The placement costs more than the scenario's fate budget of {scenario.Fate.Budget}.");
        return Batch.Complete(scenario, Seeds, seed => Run.Complete(scenario, seed, [placement]));
    }

    private static int Runs(BatchReport report, string ending) => Assert.Single(report.Endings, e => e.Ending == ending).Runs;

    private static double Share(BatchReport report, string ending) => (double)Runs(report, ending) / report.Seeds.Count;
}
