using LotrTactics.Core.Anchors;
using LotrTactics.Core.Factions;

namespace LotrTactics.Tests.GoldenRuns;

/// <summary>
/// The Entmoot turning away from war has no canonical basis: in the books it ended in wrath on 2 March 3019. So it starts
/// near zero, for Fate to raise (design §3). It rolls on the morning of 1 March while the moot still sits, and if it
/// fires, it throws Fangorn's disposition far back towards indifference, so that the Ents stay home for most of the week.
/// </summary>
public class EntmootTurnsAwayTests
{
    private const string AnchorId = "entmoot-turns-away";

    [Fact]
    public void ItRollsOnTheMorningOf1MarchAtDerndingleWhileFangornStillHoldsToNoSide()
    {
        var anchor = Assert.Single(RohanAndTheEnts.Scenario.Anchors, a => a.Id == AnchorId);
        Assert.Contains(new FactionOnSide(RohanAndTheEnts.Fangorn, Side.Neutral), anchor.Preconditions);
        Assert.Equal(0.02, anchor.Probability);

        for (ulong seed = 1; seed <= 20; seed++)
        {
            var run = RohanAndTheEnts.PlayUntilRolled(AnchorId, seed);

            Assert.Equal("1 March 3019", RohanAndTheEnts.DateOf(Assert.Single(run.AnchorRolls, r => r.Anchor == AnchorId).Tick));
        }
    }

    [Fact]
    public void WhereItFiresFangornEndsTheDayFortyPointsFurtherFromTheWarKnownToFangornAlone()
    {
        for (ulong seed = 1; seed <= 20; seed++)
        {
            var turned = RohanAndTheEnts.PlayUntilTick(seed, 2, (AnchorId, true));
            var asItWas = RohanAndTheEnts.PlayUntilTick(seed, 2, (AnchorId, false));

            // Forty points, and Treebeard's pull too where Fangorn would have come into the war that evening.
            int fangorn = asItWas.DispositionOf(RohanAndTheEnts.Fangorn);
            Assert.Equal(asItWas.SideOfFaction(RohanAndTheEnts.Fangorn) == Side.Good ? fangorn - 42 : fangorn - 40, turned.DispositionOf(RohanAndTheEnts.Fangorn));
            Assert.Equal(Side.Neutral, turned.SideOfFaction(RohanAndTheEnts.Fangorn));
            var entry = Assert.Single(turned.Chronicle.Entries, e => e.Text.Contains("The Entmoot drags on and grows cold", StringComparison.Ordinal));
            Assert.Equal([RohanAndTheEnts.Fangorn], entry.KnownTo);
        }
    }

    [Fact]
    public void WhereItFiresTheEntsDoNotMarchBefore5March()
    {
        for (ulong seed = 1; seed <= 100; seed++)
        {
            var run = RohanAndTheEnts.Play(seed, (AnchorId, true), ("ents-march", true));

            if (run.AnchorRolls.SingleOrDefault(r => r.Anchor == "ents-march") is { } march)
            {
                Assert.True(march.Tick >= 5, $"Seed {seed}: the Ents marched on {RohanAndTheEnts.DateOf(march.Tick)}.");
            }
        }
    }
}
