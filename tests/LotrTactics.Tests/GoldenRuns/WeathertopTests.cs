using LotrTactics.Core.Anchors;
using LotrTactics.Core.Characters;
using LotrTactics.Core.Decisions;
using LotrTactics.Core.Maps;

namespace LotrTactics.Tests.GoldenRuns;

/// <summary>
/// Weathertop: riders find the camp below the hill when Frodo is there, wound him with a cursed blade that weakens his
/// will, and Mordor learns where he is, so every rider takes up the hunt.
/// </summary>
public class WeathertopTests
{
    private const string AnchorId = "weathertop";

    private static readonly string[] ShireRiders = ["black-rider-1", "black-rider-2", "black-rider-3", "black-rider-4"];

    [Fact]
    public void TheAnchorRollsOnTheDayFrodoComesToWeathertop()
    {
        int rolled = 0;
        for (ulong seed = 1; seed <= 100; seed++)
        {
            var run = Milestone.PlayUntilRolled(AnchorId, seed);
            if (run.AnchorRolls.SingleOrDefault(r => r.Anchor == AnchorId) is not { } roll)
            {
                // Frodo never came there, or riders who were there already took him.
                bool came = Milestone.Texts(run).Contains("Frodo and his companions come to Weathertop.");
                Assert.True(!came || run.StateOf("frodo") != CharacterState.Active);
                continue;
            }

            rolled++;
            Assert.Contains(run.Chronicle.Entries, e => e.Tick == roll.Tick && e.Text.EndsWith(" come to Weathertop.", StringComparison.Ordinal));
        }

        Assert.InRange(rolled, 50, 100);
    }

    [Fact]
    public void WhereItFiresTheCursedBladeWeakensFrodosWillAndMordorLearnsWhereHeIs()
    {
        var wound = Assert.Single(Assert.Single(Milestone.Scenario.Anchors, a => a.Id == AnchorId).Effects.OfType<AdjustPool>());
        Assert.Equal(("frodo", Pool.Will), (wound.Character, wound.Pool));
        Assert.InRange(wound.By, -40, -20);

        for (ulong seed = 1; seed <= 10; seed++)
        {
            var attacked = Milestone.PlayUntilRolled(AnchorId, seed, (AnchorId, true));
            var spared = Milestone.PlayUntilRolled(AnchorId, seed, (AnchorId, false));
            if (attacked.AnchorRolls.SingleOrDefault(r => r.Anchor == AnchorId) is not { } roll)
            {
                continue;
            }

            // The anchor takes effect while the company is at Weathertop, so Mordor learns that Frodo is there, even if
            // the company goes on from the hill later that day.
            Assert.Equal(spared.PoolsOf("frodo").Will + wound.By, attacked.PoolsOf("frodo").Will, precision: 9);
            var belief = attacked.BeliefsOf(Milestone.Mordor).WhereIs("frodo")!;
            Assert.Equal(roll.Tick, belief.Tick);
            Assert.Equal(new AtPlace("weathertop"), belief.Position);
        }
    }

    [Fact]
    public void WhereItFiresTheRidersStillWaitingAtHobbitonTakeUpTheHunt()
    {
        var run = Milestone.PlayUntilRolled(AnchorId, seed: 1, ("black-riders-in-the-shire", false), (AnchorId, true));

        Assert.Contains(run.AnchorRolls, r => r.Anchor == AnchorId && r.Fired);
        Assert.All(ShireRiders, r => Assert.Equal("one-ring", Assert.IsType<HuntItemGoal>(Assert.Single(run.GoalsOf(r))).Item));
        Assert.Equal(CharacterState.Active, run.StateOf("frodo"));
    }
}
