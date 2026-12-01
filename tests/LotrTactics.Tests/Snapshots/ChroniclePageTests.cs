using LotrTactics.Core.Chronicles;
using LotrTactics.Core.Runs;
using LotrTactics.Tests.GoldenRuns;

namespace LotrTactics.Tests.Snapshots;

/// <summary>
/// A viewer reads the chronicle as it grows (design §11): the entries after those it has seen, from the true chronicle
/// or from one faction's view, as the command line's <c>--faction</c> does.
/// </summary>
public class ChroniclePageTests
{
    [Fact]
    public void TheEntriesAfterThoseSeenAreTheNewOnesAndSayHowManyHaveNowBeenSeen()
    {
        var run = Run.Start(HelmsDeep.Scenario, seed: 1);
        var start = run.Chronicle.After(0);
        run.SimulateTick();

        var firstDay = run.Chronicle.After(start.Seen);

        Assert.Equal((1, 1), (start.Entries.Count, start.Seen));
        Assert.StartsWith("2 March 3019: The chronicle opens at Edoras.", Assert.Single(start.Entries).Text, StringComparison.Ordinal);
        Assert.Equal(run.Chronicle.Entries.Skip(1), firstDay.Entries);
        Assert.Equal(run.Chronicle.Entries.Count, firstDay.Seen);
        Assert.Empty(run.Chronicle.After(firstDay.Seen).Entries);
    }

    [Fact]
    public void ReadingTheNewEntriesEveryTickGivesTheWholeChronicle()
    {
        var run = Run.Start(HelmsDeep.Scenario, seed: 1);
        var read = new List<ChronicleEntry>();
        int seen = 0;

        while (true)
        {
            var page = run.Chronicle.After(seen);
            read.AddRange(page.Entries);
            seen = page.Seen;
            if (run.IsOver)
            {
                break;
            }

            run.SimulateTick();
        }

        Assert.Equal(run.Chronicle.Entries, read);
    }

    [Theory]
    [InlineData(HelmsDeep.Rohan)]
    [InlineData(HelmsDeep.Isengard)]
    [InlineData(HelmsDeep.Fangorn)]
    public void AFactionsNewEntriesEveryTickGiveItsViewAndCountTheTrueChronicleAsSeen(string faction)
    {
        var run = Run.Start(HelmsDeep.Scenario, seed: 1);
        var read = new List<ChronicleEntry>();
        int seen = 0;

        while (true)
        {
            var page = run.Chronicle.After(seen, faction);
            Assert.Equal(run.Chronicle.Entries.Count, page.Seen);
            read.AddRange(page.Entries);
            seen = page.Seen;
            if (run.IsOver)
            {
                break;
            }

            run.SimulateTick();
        }

        Assert.Equal(run.Chronicle.ViewOf(faction), read);
        Assert.NotEqual(run.Chronicle.Entries.Count, read.Count);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(2)]
    public void NoOneCanHaveSeenFewerThanNoEntriesOrMoreThanThereAre(int seen)
    {
        var run = Run.Start(HelmsDeep.Scenario, seed: 1);

        Assert.Throws<ArgumentOutOfRangeException>(() => run.Chronicle.After(seen));
        Assert.Throws<ArgumentOutOfRangeException>(() => run.Chronicle.After(seen, HelmsDeep.Rohan));
    }
}
