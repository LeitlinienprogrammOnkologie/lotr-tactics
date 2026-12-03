using LotrTactics.Core.Anchors;
using LotrTactics.Core.Characters;
using LotrTactics.Core.Decisions;
using LotrTactics.Core.Factions;
using LotrTactics.Core.Maps;
using LotrTactics.Core.Runs;
using LotrTactics.Tests.Scenarios;

namespace LotrTactics.Tests.GoldenRuns;

/// <summary>
/// The Ents fall on an Isengard its host has left, and finish it (Appendix B, 2 and 3 March 3019): its garrison is
/// gone, and so are the Orcs who were felling at the forest's eaves, which the Ents passed on their way but never stopped
/// to fight. Saruman is left in Orthanc, under the Ents' watch. With the host swallowed at the Hornburg too, Isengard's
/// armies are all broken: the books' end of the week.
/// </summary>
public class EntsBreakIsengardTests
{
    private const string AnchorId = "ents-break-isengard";

    private const string HostMarches = "sarumans-host-marches";

    private const string EntsMarch = "ents-march";

    private static readonly (string, bool)[] TheEntsCome = [(HostMarches, true), (EntsMarch, true)];

    [Fact]
    public void TheEntsBreakIsengardOnTheDayTheyComeToIt()
    {
        var anchor = Assert.Single(RohanAndTheEnts.Scenario.Anchors, a => a.Id == AnchorId);
        Assert.Contains(new AnchorFired(HostMarches), anchor.Preconditions);
        Assert.Contains(new ArmyAt("ents", "isengard"), anchor.Preconditions);
        Assert.Contains(new BattleAt("isengard"), anchor.Preconditions);

        int rolled = 0;
        for (ulong seed = 1; seed <= 20; seed++)
        {
            var run = RohanAndTheEnts.PlayUntilRolled(AnchorId, seed, TheEntsCome);
            if (run.AnchorRolls.SingleOrDefault(r => r.Anchor == AnchorId) is not { } roll)
            {
                continue;
            }

            rolled++;
            Assert.Equal(Assert.Single(run.AnchorRolls, r => r.Anchor == EntsMarch).Tick, roll.Tick);
            Assert.Contains(run.Chronicle.Entries, e => e.Tick == roll.Tick && e.Text.EndsWith("The Ents come to Isengard.", StringComparison.Ordinal));
        }

        Assert.InRange(rolled, 18, 20);
    }

    [Fact]
    public void BrokenIsengardHasNoGarrisonAndNoFellersLeftIsTheEntsAndSarumanStaysInIt()
    {
        for (ulong seed = 1; seed <= 20; seed++)
        {
            var run = RohanAndTheEnts.PlayUntilRolled(AnchorId, seed, [.. TheEntsCome, (AnchorId, true)]);
            if (run.AnchorRolls.SingleOrDefault(r => r.Anchor == AnchorId) is not { } roll)
            {
                continue;
            }

            if (!run.IsOver)
            {
                run.SimulateTick();
            }

            Assert.DoesNotContain(run.Armies, a => a.Id is "isengard-garrison" or "tree-fellers");
            Assert.Equal(
                [("isengard-garrison", Broken.Removed, roll.Tick), ("tree-fellers", Broken.Removed, roll.Tick)],
                run.BrokenArmies.Where(b => b.Army is "isengard-garrison" or "tree-fellers").Select(b => (b.Army, b.How, b.Tick)));
            Assert.Equal(RohanAndTheEnts.Fangorn, run.OwnerOf("isengard"));
            var entry = Assert.Single(run.Chronicle.Entries, e => e.Text.Contains("The Ents fall on Isengard", StringComparison.Ordinal));
            Assert.Equal([RohanAndTheEnts.Isengard, RohanAndTheEnts.Fangorn], entry.KnownTo);
            if (run.StateOf("treebeard") == CharacterState.Active)
            {
                Assert.Equal([new HoldPlaceGoal("isengard", 1)], run.GoalsOf("treebeard"));
            }

            if (run.StateOf("saruman") != CharacterState.Killed)
            {
                Assert.Equal(new AtPlace("isengard"), Assert.Single(run.Companies, c => c.Has("saruman")).Position);
            }
        }
    }

    [Fact]
    public void WithTheHostKeptAtHomeTheEntsCannotBreakIsengard()
    {
        for (ulong seed = 1; seed <= 10; seed++)
        {
            var run = RohanAndTheEnts.Play(seed, (HostMarches, false), (EntsMarch, true), (AnchorId, true));

            Assert.Contains(run.Chronicle.Entries, e => e.Text.EndsWith("The Ents come to Isengard.", StringComparison.Ordinal));
            Assert.DoesNotContain(run.AnchorRolls, r => r.Anchor == AnchorId);
            Assert.NotEqual("isengard-broken", run.EndedBy);
        }
    }

    [Fact]
    public void WhenEveryCanonicalAnchorFiresAndTheEntmootDecidesBy3MarchIsengardsArmiesAreBrokenOn4March()
    {
        // The Entmoot is no anchor: in runs where it brings Fangorn into the war later, or never, the Ents and the Huorns
        // come later, or never, and the week ends otherwise.
        (string, bool)[] canon =
        [
            ("three-hunters-meet-gandalf", true), ("eomer-arrested", true), (HostMarches, true), ("gandalf-heals-theoden", true),
            (EntsMarch, true), ("second-battle-of-the-fords", true), ("gandalf-seeks-erkenbrand", true), (AnchorId, true),
            ("huorns-gather", true), ("dawn-at-the-hornburg", true), ("huorns-swallow-the-host", true),
            ("hornburg-stormed", false), ("entmoot-turns-away", false),
        ];

        int decided = 0, broken = 0;
        for (ulong seed = 1; seed <= 40; seed++)
        {
            var run = RohanAndTheEnts.Play(seed, canon);
            if (run.SideChanges.FirstOrDefault(c => c.Faction == RohanAndTheEnts.Fangorn && c.To == TestSides.Good) is not { Tick: <= 3 })
            {
                continue;
            }

            decided++;
            if (run.EndedBy == "isengard-broken")
            {
                broken++;
                Assert.Equal("4 March 3019", RohanAndTheEnts.DateOf(run.Tick));
                Assert.Equal(
                    ["dunlendings", "isengard-garrison", "tree-fellers", "uruk-hai"],
                    run.BrokenArmies.Where(b => b.Faction == RohanAndTheEnts.Isengard && b.How == Broken.Removed).Select(b => b.Army).Order(StringComparer.Ordinal));
            }
        }

        Assert.InRange(decided, 15, 40);
        Assert.InRange(broken, decided * 3 / 4, decided);
    }
}
