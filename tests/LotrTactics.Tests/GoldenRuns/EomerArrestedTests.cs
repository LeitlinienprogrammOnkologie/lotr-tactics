using LotrTactics.Core.Anchors;
using LotrTactics.Core.Characters;

namespace LotrTactics.Tests.GoldenRuns;

/// <summary>
/// Éomer comes home to Edoras on 1 March 3019 having let the three hunters go, and at Gríma's word he is arrested and
/// held, until the king, healed, sets him free. A prisoner of Gríma's company, he can also slip away by himself.
/// </summary>
public class EomerArrestedTests
{
    private const string AnchorId = "eomer-arrested";

    private const string Meeting = "three-hunters-meet-gandalf";

    private const string Healing = "gandalf-heals-theoden";

    [Fact]
    public void EomerIsArrestedOnTheEveningHeComesHomeHeldByGrima()
    {
        var anchor = Assert.Single(RohanAndTheEnts.Scenario.Anchors, a => a.Id == AnchorId);
        Assert.Contains(new AnchorNotFired(Healing), anchor.Preconditions);

        for (ulong seed = 1; seed <= 10; seed++)
        {
            var run = RohanAndTheEnts.PlayUntilTick(seed, 2, (AnchorId, true));

            Assert.Equal("1 March 3019", RohanAndTheEnts.DateOf(Assert.Single(run.AnchorRolls, r => r.Anchor == AnchorId).Tick));
            Assert.Equal(CharacterState.Subdued, run.StateOf("eomer"));
            Assert.True(Assert.Single(run.Companies, c => c.Has("eomer")).Has("grima"));
            var taken = Assert.Single(run.Chronicle.Entries, e => e.Kind == "subdued");
            Assert.Equal("1 March 3019: Éomer is seized and held prisoner by Gríma.", taken.Text);
            Assert.Equal([RohanAndTheEnts.Rohan, RohanAndTheEnts.Isengard], taken.KnownTo);
        }
    }

    [Fact]
    public void TheHealingSetsHimFreeIfHeIsStillHeldAndHeJoinsTheKingsCompany()
    {
        int freedByTheKing = 0;
        for (ulong seed = 1; seed <= 20; seed++)
        {
            var run = RohanAndTheEnts.PlayUntilTick(seed, 3, (Meeting, true), (AnchorId, true), (Healing, true));

            Assert.Equal(CharacterState.Active, run.StateOf("eomer"));
            Assert.True(Assert.Single(run.Companies, c => c.Has("eomer")).Has("theoden"));
            var freed = Assert.Single(run.Chronicle.Entries, e => e.Kind == "escape");
            Assert.Equal("Éomer is out of the hands of Gríma, and free again.", freed.Text[(freed.Text.IndexOf(':', StringComparison.Ordinal) + 2)..]);
            if (!run.SkippedEffects.Any(s => s.Anchor == Healing))
            {
                // Still held when Gandalf came: freed by the king, right after the healing's own entry.
                freedByTheKing++;
                var healing = Assert.Single(run.Chronicle.Entries, e => e.Text.Contains("Gandalf comes before the king", StringComparison.Ordinal));
                Assert.True(run.Chronicle.Entries.ToList().IndexOf(freed) > run.Chronicle.Entries.ToList().IndexOf(healing));
            }
        }

        Assert.InRange(freedByTheKing, 12, 20);
    }

    [Fact]
    public void WhereHeWasNeverArrestedTheHealingCannotFreeHimAndTheChronicleSaysSo()
    {
        for (ulong seed = 1; seed <= 10; seed++)
        {
            var run = RohanAndTheEnts.PlayUntilTick(seed, 3, (Meeting, true), (AnchorId, false), (Healing, true));

            var skipped = Assert.Single(run.SkippedEffects);
            Assert.Equal((2, Healing, "eomer"), (skipped.Tick, skipped.Anchor, skipped.Subject));
            Assert.Equal(new ChangeState("eomer", CharacterState.Active), skipped.Effect);
            Assert.Contains(run.Chronicle.Entries, e => e.Text == "2 March 3019: Gandalf heals Théoden at Edoras, but Éomer can play no part in it.");
            Assert.True(Assert.Single(run.Companies, c => c.Has("eomer")).Has("theoden"));
        }
    }
}
