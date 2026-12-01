using LotrTactics.Core.Anchors;
using LotrTactics.Core.Characters;
using LotrTactics.Core.Decisions;
using LotrTactics.Core.Maps;

namespace LotrTactics.Tests.GoldenRuns;

/// <summary>
/// On 3 March 3019, with word that the Fords are lost, Gandalf leaves the king's company and rides off alone to find
/// Erkenbrand, who has been cut off in the Westfold, while Théoden makes for the Hornburg without him.
/// </summary>
public class GandalfSeeksErkenbrandTests
{
    private const string Fords = "second-battle-of-the-fords";

    private const string AnchorId = "gandalf-seeks-erkenbrand";

    [Fact]
    public void TheAnchorFollowsTheFordsAndRollsOn3MarchWhileErkenbrandWaitsInTheWestfold()
    {
        var anchor = Assert.Single(HelmsDeep.Scenario.Anchors, a => a.Id == AnchorId);
        Assert.Contains(new AnchorFired(Fords), anchor.Preconditions);

        for (ulong seed = 1; seed <= 20; seed++)
        {
            var run = HelmsDeep.PlayUntilRolled(AnchorId, seed, (Fords, true));
            if (run.AnchorRolls.SingleOrDefault(r => r.Anchor == AnchorId) is not { } roll)
            {
                // The Fords never rolled: Erkenbrand was not there to be cut off.
                Assert.DoesNotContain(run.AnchorRolls, r => r.Anchor == Fords);
                continue;
            }

            Assert.Equal("3 March 3019", HelmsDeep.DateOf(roll.Tick));
        }
    }

    [Fact]
    public void WhereItFiresGandalfRidesToErkenbrandInTheWestfoldAndTheKingComesToTheHornburgWithoutHim()
    {
        int found = 0;
        for (ulong seed = 1; seed <= 20; seed++)
        {
            var run = HelmsDeep.PlayUntilTick(seed, 2, (Fords, true), (AnchorId, true));
            if (!run.AnchorRolls.Any(r => r.Anchor == AnchorId))
            {
                continue;
            }

            found++;
            var gandalfs = Assert.Single(run.Companies, c => c.Has("gandalf"));
            Assert.True(gandalfs.Has("erkenbrand"));
            Assert.Equal(new AtPlace("westfold"), gandalfs.Position);
            Assert.Equal("westfold", Assert.IsType<HoldPlaceGoal>(Assert.Single(run.GoalsOf("gandalf"))).Place);
            if (run.StateOf("theoden") == CharacterState.Active)
            {
                Assert.Equal(new AtPlace("hornburg"), Assert.Single(run.Companies, c => c.Has("theoden")).Position);
            }

            Assert.Contains(run.Chronicle.ViewOf(HelmsDeep.FreePeoples), e => e.Text.Contains("Gandalf", StringComparison.Ordinal) && e.Text.Contains("Erkenbrand", StringComparison.Ordinal));
        }

        Assert.InRange(found, 15, 20);
    }

    [Fact]
    public void WithoutTheFordsGandalfNeverLeavesTheKing()
    {
        for (ulong seed = 1; seed <= 20; seed++)
        {
            var run = HelmsDeep.PlayUntilTick(seed, 2, (Fords, false), (AnchorId, true));

            Assert.DoesNotContain(run.AnchorRolls, r => r.Anchor == AnchorId);
            Assert.IsType<ProtectPlaceGoal>(Assert.Single(run.GoalsOf("gandalf")));
            if (run.StateOf("theoden") == CharacterState.Active && run.StateOf("gandalf") == CharacterState.Active)
            {
                Assert.Contains(run.Companies, c => c.Has("gandalf") && c.Has("theoden"));
            }
        }
    }
}
