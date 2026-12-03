using LotrTactics.Core.Batches;
using LotrTactics.Core.Placements;
using LotrTactics.Core.Runs;

namespace LotrTactics.Tests.GoldenRuns;

/// <summary>
/// The exit checks of milestone 3 that batch runs settle (design §15, ticket 14): over seeds 1 to 1,000 and again over
/// seeds 1,001 to 2,000 of Rohan and the Ents with no fate placements, Isengard's armies broken, the books' end, is the
/// most common ending but never certain, the Hornburg falls often enough to matter, no more than three runs in ten are
/// left undecided, the Entmoot brings Fangorn into the war in most runs but not all, Rohan stays in the war in nearly
/// every run, and Fate's placements on the Ents' march and on the healing of Théoden visibly move how runs end. The user
/// took the targets on 1 December 2026; the numbers they were tuned to, and why, are in docs/m3-tuning.md.
/// </summary>
public class RohanAndTheEntsTargetTests
{
    private const string Broken = "isengard-broken";

    private const string Falls = "hornburg-falls";

    private const string EntsMarch = "ents-march";

    private const string Healing = "gandalf-heals-theoden";

    private static readonly SeedRange Seeds = new(First: 1, Count: 1000);

    private static readonly SeedRange OtherSeeds = new(First: 1001, Count: 1000);

    private static readonly Lazy<BatchReport> AsItStands = new(() => Batch.Complete(RohanAndTheEnts.Scenario, Seeds));

    private static readonly Lazy<BatchReport> AsItStandsOnOtherSeeds = new(() => Batch.Complete(RohanAndTheEnts.Scenario, OtherSeeds));

    public static TheoryData<int> SeedRanges => new() { 1, 1001 };

    [Theory]
    [MemberData(nameof(SeedRanges))]
    public void IsengardsArmiesAreBrokenInFortyFiveToSixtyFivePercentOfRunsTheMostCommonEndingButNeverCertain(int firstSeed)
    {
        var report = ReportFrom(firstSeed);

        Assert.InRange(Share(report, Broken), 0.45, 0.65);
        Assert.All(report.Endings.Where(e => e.Ending != Broken), e => Assert.True(e.Runs < Runs(report, Broken), $"{e.Ending} ended {e.Runs} runs."));
    }

    [Theory]
    [MemberData(nameof(SeedRanges))]
    public void TheHornburgFallsInFifteenToThirtyFivePercentOfRuns(int firstSeed)
    {
        Assert.InRange(Share(ReportFrom(firstSeed), Falls), 0.15, 0.35);
    }

    [Theory]
    [MemberData(nameof(SeedRanges))]
    public void TimeRunningOutAndTheEndingRuleTogetherEndAtMostThirtyPercentOfRuns(int firstSeed)
    {
        var report = ReportFrom(firstSeed);

        int others = report.Endings.Where(e => e.Ending is not (Broken or Falls)).Sum(e => e.Runs);
        Assert.True(others <= report.Seeds.Count * 0.30, $"Time or the ending rule ended {others} of {report.Seeds.Count} runs.");
        Assert.Equal(report.Seeds.Count, report.Endings.Sum(e => e.Runs));
    }

    [Theory]
    [MemberData(nameof(SeedRanges))]
    public void FangornEndsOnTheGoodSideInSixtyFiveToEightyFivePercentOfRuns(int firstSeed)
    {
        var report = ReportFrom(firstSeed);

        Assert.InRange((double)Sides(report, RohanAndTheEnts.Fangorn).On("good") / report.Seeds.Count, 0.65, 0.85);
    }

    [Theory]
    [MemberData(nameof(SeedRanges))]
    public void RohanEndsOnTheGoodSideInAtLeastNinetyPercentOfRuns(int firstSeed)
    {
        var report = ReportFrom(firstSeed);

        Assert.True(Sides(report, RohanAndTheEnts.Rohan).On("good") >= report.Seeds.Count * 0.90, $"Rohan ended on the good side in {Sides(report, RohanAndTheEnts.Rohan).On("good")} of {report.Seeds.Count} runs.");
    }

    [Theory]
    [MemberData(nameof(SeedRanges))]
    public void LoweringTheEntsMarchByFiftyPointsLowersHowOftenIsengardsArmiesAreBrokenByAtLeastFifteenPoints(int firstSeed)
    {
        // Without the Ents, Isengard keeps its garrison, so its armies are never all broken, however the Hornburg goes.
        var lowered = WithPlacement(firstSeed, new Placement(EntsMarch, Shift: -50, Tick: 0));

        double asItStands = Share(ReportFrom(firstSeed), Broken);
        double withoutTheEnts = Share(lowered, Broken);
        Assert.True(withoutTheEnts <= asItStands - 0.15, $"With the Ents' march lowered, Isengard's armies were broken in {withoutTheEnts:P1} of runs, against {asItStands:P1}.");
    }

    [Theory]
    [MemberData(nameof(SeedRanges))]
    public void LoweringTheHealingOfTheodenByFiftyPointsRaisesHowOftenTheHornburgFallsByAtLeastTenPoints(int firstSeed)
    {
        // Without the healing no éoreds ride, and Gandalf never leaves the king to find Erkenbrand, so no help comes at dawn.
        var lowered = WithPlacement(firstSeed, new Placement(Healing, Shift: -50, Tick: 0));

        double asItStands = Share(ReportFrom(firstSeed), Falls);
        double withoutTheHealing = Share(lowered, Falls);
        Assert.True(withoutTheHealing >= asItStands + 0.10, $"With the healing lowered, the Hornburg fell in {withoutTheHealing:P1} of runs, against {asItStands:P1}.");
    }

    private static BatchReport ReportFrom(int firstSeed) => firstSeed == 1 ? AsItStands.Value : AsItStandsOnOtherSeeds.Value;

    /// <summary>
    /// The batch over the seed range that starts at <paramref name="firstSeed"/>, with Fate making
    /// <paramref name="placement"/> at the start of every run, paid from the scenario's own budget.
    /// </summary>
    private static BatchReport WithPlacement(int firstSeed, Placement placement)
    {
        var scenario = RohanAndTheEnts.Scenario;
        Assert.True(scenario.Fate.CostOf(placement.Shift) <= scenario.Fate.Budget, $"The placement costs more than the scenario's fate budget of {scenario.Fate.Budget}.");
        return Batch.Complete(scenario, firstSeed == 1 ? Seeds : OtherSeeds, seed => Run.Complete(scenario, seed, [placement]));
    }

    private static FactionSideTally Sides(BatchReport report, string faction) => Assert.Single(report.Sides, s => s.Faction == faction);

    private static int Runs(BatchReport report, string ending) => Assert.Single(report.Endings, e => e.Ending == ending).Runs;

    private static double Share(BatchReport report, string ending) => (double)Runs(report, ending) / report.Seeds.Count;
}
