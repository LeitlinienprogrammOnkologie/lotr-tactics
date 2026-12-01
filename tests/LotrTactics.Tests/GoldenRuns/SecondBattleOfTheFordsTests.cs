using LotrTactics.Core.Anchors;
using LotrTactics.Core.Characters;
using LotrTactics.Core.Decisions;
using LotrTactics.Core.Maps;

namespace LotrTactics.Tests.GoldenRuns;

/// <summary>
/// The second battle of the Fords of Isen, on 2 March 3019 (Appendix B): Isengard's army scatters the Westfold's riders,
/// and Erkenbrand, cut off from the Deep, gathers what men he can in the Westfold instead of riding on to the Hornburg.
/// </summary>
public class SecondBattleOfTheFordsTests
{
    private const string AnchorId = "second-battle-of-the-fords";

    [Fact]
    public void TheAnchorRollsOn2MarchWhenTheFordsAreFoughtOverWithErkenbrandStillStandingThere()
    {
        var anchor = Assert.Single(HelmsDeep.Scenario.Anchors, a => a.Id == AnchorId);
        Assert.Contains(new BattleAt("fords-of-isen"), anchor.Preconditions);

        int rolled = 0;
        for (ulong seed = 1; seed <= 100; seed++)
        {
            var run = HelmsDeep.PlayUntilRolled(AnchorId, seed);
            if (run.AnchorRolls.SingleOrDefault(r => r.Anchor == AnchorId) is not { } roll)
            {
                // Erkenbrand fell at the Fords, or retreated from them with his riders, so he was not there to be cut off.
                var lastOf2March = HelmsDeep.PlayUntilTick(seed, 1);
                Assert.False(
                    lastOf2March.StateOf("erkenbrand") == CharacterState.Active
                    && Assert.Single(lastOf2March.Companies, c => c.Has("erkenbrand")).Position == new AtPlace("fords-of-isen"),
                    $"Seed {seed}: Erkenbrand stood at the Fords at the end of 2 March, but the anchor did not roll.");
                continue;
            }

            rolled++;
            Assert.Equal("2 March 3019", HelmsDeep.DateOf(roll.Tick));
            Assert.Contains(run.Chronicle.Entries, e => e.Tick == roll.Tick && e.Text.Contains("Battle is joined at Fords of Isen", StringComparison.Ordinal));
        }

        Assert.InRange(rolled, 75, 100);
    }

    [Fact]
    public void WhereItFiresErkenbrandIsCutOffFromTheDeepAndHoldsOnInTheWestfold()
    {
        int fired = 0;
        for (ulong seed = 1; seed <= 20; seed++)
        {
            var run = HelmsDeep.PlayUntilTick(seed, 2, (AnchorId, true));
            if (!run.AnchorRolls.Any(r => r.Anchor == AnchorId))
            {
                continue;
            }

            fired++;
            Assert.Equal(new AtPlace("westfold"), Assert.Single(run.Companies, c => c.Has("erkenbrand")).Position);
            Assert.Equal("westfold", Assert.IsType<HoldPlaceGoal>(Assert.Single(run.GoalsOf("erkenbrand"))).Place);
            Assert.Contains(run.Chronicle.ViewOf(HelmsDeep.Rohan), e => e.Text.Contains("Erkenbrand", StringComparison.Ordinal) && e.Text.Contains("Westfold", StringComparison.Ordinal));
        }

        Assert.InRange(fired, 15, 20);
    }

    [Fact]
    public void WhereItMissesErkenbrandRidesOnToTheHornburg()
    {
        int reached = 0;
        for (ulong seed = 1; seed <= 20; seed++)
        {
            var run = HelmsDeep.PlayUntilTick(seed, 2, (AnchorId, false));
            if (run.AnchorRolls.Any(r => r.Anchor == AnchorId) && run.StateOf("erkenbrand") == CharacterState.Active)
            {
                reached += Assert.Single(run.Companies, c => c.Has("erkenbrand")).Position == new AtPlace("hornburg") ? 1 : 0;
            }
        }

        Assert.InRange(reached, 12, 20);
    }
}
