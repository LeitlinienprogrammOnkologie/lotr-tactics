using LotrTactics.Core.Runs;
using LotrTactics.Core.Snapshots;
using LotrTactics.Tests.InventedWorld;

namespace LotrTactics.Tests.Snapshots;

/// <summary>
/// The snapshot of a run played on after its ending (design §10, spec P7) says how many days it has been, so that a viewer
/// can tell the day a run ended from those after it. That of any other run says nothing of it.
/// </summary>
public class PlayingOnSnapshotTests
{
    [Fact]
    public void ASnapshotHoldsTheDaysARunHasBeenPlayedOnPastItsEndingAndReadsBackAsItWasWritten()
    {
        // The Ember War ends on tick 18, 19 Sowing.
        var run = EmberWar.Play();

        run.PlayOn();
        run.PlayOn();
        var snapshot = run.Snapshot();

        Assert.Equal((20, "21 Sowing 412", "crown-wins", 2), (snapshot.Tick, snapshot.Date, snapshot.EndedBy, snapshot.DaysPlayedOn));
        Assert.Contains("\"daysPlayedOn\":2", RunJson.Write(snapshot), StringComparison.Ordinal);
        Assert.Equivalent(snapshot, RunJson.ReadSnapshot(RunJson.Write(snapshot)), strict: true);
    }

    [Fact]
    public void ASnapshotOfARunThatHasNotBeenPlayedOnSaysNothingOfIt()
    {
        string json = RunJson.Write(EmberWar.Play().Snapshot());

        Assert.DoesNotContain("playedOn", json, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(0, RunJson.ReadSnapshot(json).DaysPlayedOn);
    }
}
