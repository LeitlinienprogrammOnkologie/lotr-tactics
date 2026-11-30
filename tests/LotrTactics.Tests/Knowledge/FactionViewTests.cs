using LotrTactics.Core.Chronicles;
using LotrTactics.Core.Runs;
using LotrTactics.Tests.Scenarios;

namespace LotrTactics.Tests.Knowledge;

/// <summary>
/// Each chronicle entry records which factions know about it (design §11), and a faction's view of the chronicle shows
/// only those entries. A company's own factions know where it goes, a sighting is known to the factions that made it,
/// and a faction that sights a company also learns how it moved that day.
/// </summary>
public class FactionViewTests
{
    private const string Travellers = WatchScenario.Travellers;
    private const string Watchers = WatchScenario.Watchers;

    [Fact]
    public void ACompanysMovementsAreKnownToItsOwnFactionAndTheRunsStartAndDeadlineToEveryFaction()
    {
        // The watch waits at Dunmere and never meets the walkers.
        var run = Run.Complete(WatchScenario.Load(WatchScenario.Json(walkersGo: "brookend", watchAt: "dunmere")), seed: 1);

        Assert.Equal(
            [
                new ChronicleEntry(0, "23 September 3018", "23 September 3018: the run starts.") { KnownTo = [Travellers, Watchers] },
                new ChronicleEntry(0, "23 September 3018", "23 September 3018: The walkers set out from Ashford for Brookend.") { KnownTo = [Travellers] },
                new ChronicleEntry(1, "24 September 3018", "24 September 3018: The walkers arrive at Brookend.") { KnownTo = [Travellers] },
                new ChronicleEntry(37, "30 October 3018", "30 October 3018: the deadline passes.") { KnownTo = [Travellers, Watchers] },
            ],
            run.Chronicle.Entries);
    }

    [Fact]
    public void AFactionsViewHidesTheEntriesItDoesNotKnowAbout()
    {
        var run = Run.Complete(WatchScenario.Load(WatchScenario.Json(walkersGo: "brookend", watchAt: "dunmere")), seed: 1);

        Assert.Equal(
            ["23 September 3018: the run starts.", "30 October 3018: the deadline passes."],
            run.Chronicle.ViewOf(Watchers).Select(e => e.Text));
        Assert.Equal("23 September 3018: the run starts.\n30 October 3018: the deadline passes.\n", run.Chronicle.ToText(Watchers));
        Assert.Equal(run.Chronicle.ToText(), run.Chronicle.ToText(Travellers));
    }

    [Fact]
    public void ASightingIsKnownToTheSearchersFactionWhichAlsoLearnsHowTheSightedCompanyMovedThatDay()
    {
        // The walkers reach Brookend on the second day, where a sharp-eyed watch stands.
        var run = Run.Start(WatchScenario.Load(WatchScenario.Json(walkersGo: "brookend", walkerStealth: 1, friendStealth: 1, watcherPerception: 10)), seed: 1);

        run.Step();
        run.Step();

        Assert.Equal([Travellers], Entry(run, "23 September 3018: The walkers set out from Ashford for Brookend.").KnownTo);
        Assert.Equal([Travellers, Watchers], Entry(run, "24 September 3018: The walkers arrive at Brookend.").KnownTo);
        Assert.Equal([Watchers], Entry(run, "24 September 3018: The watch spot The walkers at Brookend.").KnownTo);
    }

    [Fact]
    public void AnEndingThatACharacterReachedIsKnownOnlyToThoseWhoKnowWhereTheirCompanyIs()
    {
        var run = Run.Complete(
            WatchScenario.Load(WatchScenario.Json(walkersGo: "brookend", watchAt: "dunmere", ends: TestScenario.Reaches("walker", "brookend") + ",")),
            seed: 1);

        Assert.Equal("reached", run.EndedBy);
        Assert.Equal([Travellers], run.Chronicle.Entries[^1].KnownTo);
    }

    private static ChronicleEntry Entry(Run run, string text) => Assert.Single(run.Chronicle.Entries, e => e.Text == text);
}
