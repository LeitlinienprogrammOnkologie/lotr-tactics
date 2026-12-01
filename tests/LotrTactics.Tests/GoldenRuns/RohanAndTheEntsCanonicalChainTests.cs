using LotrTactics.Core.Batches;

namespace LotrTactics.Tests.GoldenRuns;

/// <summary>
/// With its anchors, the week usually goes as in the books, but not always (ticket 11): over seeds 1 to 1,000 with no fate
/// placements, the Ents march, Théoden is freed, Isengard is taken and the Huorns come in a meaningful share of runs, and
/// none of them is certain. Ticket 14 tunes the shares to the milestone's targets; these only hold the chain together.
/// </summary>
public class RohanAndTheEntsCanonicalChainTests
{
    private static readonly Lazy<BatchReport> Report = new(() => Batch.Complete(RohanAndTheEnts.Scenario, new SeedRange(First: 1, Count: 1000)));

    public static TheoryData<string> ChainAnchors => ["ents-march", "gandalf-heals-theoden", "huorns-gather", "ents-break-isengard", "huorns-swallow-the-host"];

    [Theory]
    [MemberData(nameof(ChainAnchors))]
    public void EachLinkOfTheCanonicalChainFiresInMostRunsButNotAll(string anchor)
    {
        var tally = Assert.Single(Report.Value.Anchors, a => a.Anchor == anchor);

        Assert.InRange(tally.Fired / 1000.0, 0.45, 0.99);
    }

    [Fact]
    public void FangornTakesIsengardInMostRunsButNotAll()
    {
        var isengard = Assert.Single(Report.Value.Captures, c => c.Place == "isengard");

        Assert.InRange(isengard.Runs / 1000.0, 0.6, 0.99);
    }

    [Fact]
    public void IsengardsArmiesAreBrokenInAMeaningfulShareOfRunsAndEveryEndingHappens()
    {
        var endings = Report.Value.Endings.ToDictionary(e => e.Ending, e => e.Runs / 1000.0);

        Assert.Equal(["hornburg-falls", "isengard-broken", "out-of-time"], endings.Keys.Order(StringComparer.Ordinal));
        Assert.InRange(endings["isengard-broken"], 0.35, 0.8);
        Assert.InRange(endings["hornburg-falls"], 0.05, 0.5);
        Assert.InRange(endings["out-of-time"], 0.05, 0.4);
    }
}
