using LotrTactics.Core.Anchors;
using LotrTactics.Core.Decisions;
using LotrTactics.Core.Maps;

namespace LotrTactics.Tests.GoldenRuns;

/// <summary>
/// Saruman's host, holding Isengard since the run began, is sent out on the evening of 1 March 3019 to take the
/// Hornburg, so that it marches on 2 March, reaching the Fords of Isen that day (Appendix B) and the Hornburg on the
/// 3rd. Its orders are a rewrite of its armies' goals, not a new army.
/// </summary>
public class SarumansHostMarchesTests
{
    private const string AnchorId = "sarumans-host-marches";

    private static readonly string[] Host = ["uruk-hai", "dunlendings"];

    [Fact]
    public void TheHostIsSentOutOnTheEveningOf1MarchWhileItStillHoldsIsengard()
    {
        var anchor = Assert.Single(RohanAndTheEnts.Scenario.Anchors, a => a.Id == AnchorId);
        Assert.Contains(new ArmyAt("uruk-hai", "isengard"), anchor.Preconditions);

        for (ulong seed = 1; seed <= 10; seed++)
        {
            var run = RohanAndTheEnts.PlayUntilTick(seed, 2, (AnchorId, true));

            Assert.Equal("1 March 3019", RohanAndTheEnts.DateOf(Assert.Single(run.AnchorRolls, r => r.Anchor == AnchorId).Tick));
            Assert.All(Host, id =>
            {
                var army = Assert.Single(run.Armies, a => a.Id == id);
                Assert.Equal(new AtPlace("isengard"), army.Position);
                Assert.Equal([new CapturePlaceGoal("hornburg", 1)], army.Goals);
            });
            var orders = Assert.Single(run.Chronicle.Entries, e => e.Text.Contains("The gates of Isengard are thrown open", StringComparison.Ordinal));
            Assert.Equal([RohanAndTheEnts.Isengard], orders.KnownTo);
        }
    }

    [Fact]
    public void SentOutTheHostLeavesIsengardOn2MarchAndBesiegesTheHornburgOn3March()
    {
        for (ulong seed = 1; seed <= 10; seed++)
        {
            var run = RohanAndTheEnts.PlayUntilTick(seed, 4, (AnchorId, true));

            Assert.Contains(run.Chronicle.Entries, e => e.Text == "2 March 3019: Saruman's Uruk-hai march out of Isengard towards Nan Curunír.");
            Assert.Contains(run.Chronicle.Entries, e => e.Text == "2 March 3019: Saruman's Dunlendings come to Fords of Isen.");
            Assert.Contains(run.Chronicle.Entries, e => e.Text == "3 March 3019: The enemy closes about Hornburg, and the siege begins.");
        }
    }

    [Fact]
    public void KeptAtHomeTheHostHoldsIsengardAndTheWestfoldSeesNoWar()
    {
        for (ulong seed = 1; seed <= 10; seed++)
        {
            var run = RohanAndTheEnts.Play(seed, (AnchorId, false));

            Assert.All(Host, id => Assert.Equal([new HoldPlaceGoal("isengard", 1)], Assert.Single(run.FieldedArmies, a => a.Id == id).Goals));
            Assert.DoesNotContain(run.Chronicle.Entries, e => e.Text.Contains("Uruk-hai march out", StringComparison.Ordinal));
            Assert.DoesNotContain(run.Chronicle.Entries, e => e.Text.Contains("Dunlendings march out", StringComparison.Ordinal));
            Assert.Equal(RohanAndTheEnts.Rohan, run.OwnerOf("hornburg"));
            Assert.Equal(RohanAndTheEnts.Rohan, run.OwnerOf("fords-of-isen"));
        }
    }
}
