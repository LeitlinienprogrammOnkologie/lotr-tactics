using LotrTactics.Core.Anchors;
using LotrTactics.Core.Characters;
using LotrTactics.Core.Decisions;
using LotrTactics.Core.Factions;
using LotrTactics.Core.Maps;
using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Scenarios;

namespace LotrTactics.Tests.GoldenRuns;

/// <summary>
/// Helm's Deep's six anchors, carried over to a week that starts on 30 February 3019 with the king under Gríma's hold
/// (milestone 2's ticket 15; spec "Map and scenario data"). The host now marches only if Saruman sends it, the king and
/// his éoreds only if Gandalf heals him, and the Huorns come only if Fangorn has come into the war. Gandalf leaves the
/// king to seek Erkenbrand only if he healed him first; and in runs without the healing there are no éoreds for the
/// storming of the Hornburg to shake, which the chronicle notes.
/// </summary>
public class RohanAndTheEntsHelmsDeepAnchorTests
{
    private const string Fords = "second-battle-of-the-fords";

    private const string Seeks = "gandalf-seeks-erkenbrand";

    private const string Gather = "huorns-gather";

    private const string Dawn = "dawn-at-the-hornburg";

    private const string Swallow = "huorns-swallow-the-host";

    private const string Stormed = "hornburg-stormed";

    private const string Healing = "gandalf-heals-theoden";

    private static readonly (string, bool)[] HostAndKingRide =
        [("three-hunters-meet-gandalf", true), ("sarumans-host-marches", true), (Healing, true)];

    [Fact]
    public void TheFordsAreFoughtOn2MarchAndErkenbrandIsCutOffInTheWestfold()
    {
        int rolled = 0;
        for (ulong seed = 1; seed <= 100; seed++)
        {
            var run = RohanAndTheEnts.PlayUntilRolled(Fords, seed, [.. HostAndKingRide, (Fords, true)]);
            if (run.AnchorRolls.SingleOrDefault(r => r.Anchor == Fords) is not { } roll)
            {
                // Erkenbrand fell at the Fords, or fell back from them with his riders.
                continue;
            }

            rolled++;
            Assert.Equal("2 March 3019", RohanAndTheEnts.DateOf(roll.Tick));
            Assert.Equal(new AtPlace("westfold"), Assert.Single(run.Companies, c => c.Has("erkenbrand")).Position);
            Assert.Equal([new HoldPlaceGoal("westfold", 1)], run.GoalsOf("erkenbrand"));
        }

        Assert.InRange(rolled, 75, 100);
    }

    [Fact]
    public void GandalfLeavesTheKingForErkenbrandOn3MarchOnlyIfHeHealedHimFirst()
    {
        var anchor = Assert.Single(RohanAndTheEnts.Scenario.Anchors, a => a.Id == Seeks);
        Assert.Contains(new AnchorFired(Healing), anchor.Preconditions);
        Assert.Contains(new AnchorFired(Fords), anchor.Preconditions);

        int found = 0;
        for (ulong seed = 1; seed <= 20; seed++)
        {
            var unhealed = RohanAndTheEnts.PlayUntilTick(seed, 5, ("three-hunters-meet-gandalf", true), ("sarumans-host-marches", true), (Healing, false), (Fords, true), (Seeks, true));
            Assert.DoesNotContain(unhealed.AnchorRolls, r => r.Anchor == Seeks);

            var run = RohanAndTheEnts.PlayUntilTick(seed, 4, [.. HostAndKingRide, (Fords, true), (Seeks, true)]);
            if (run.AnchorRolls.SingleOrDefault(r => r.Anchor == Seeks) is not { } roll)
            {
                continue;
            }

            found++;
            Assert.Equal("3 March 3019", RohanAndTheEnts.DateOf(roll.Tick));
            var gandalfs = Assert.Single(run.Companies, c => c.Has("gandalf"));
            Assert.True(gandalfs.Has("erkenbrand"));
            Assert.False(gandalfs.Has("theoden"));
            Assert.Equal(new AtPlace("westfold"), gandalfs.Position);
        }

        Assert.InRange(found, 15, 20);
    }

    [Fact]
    public void TheHuornsGatherOnTheFirstNightOfTheSiegeIfFangornHasComeIntoTheWar()
    {
        var anchor = Assert.Single(RohanAndTheEnts.Scenario.Anchors, a => a.Id == Gather);
        Assert.Contains(new BattleAt("hornburg"), anchor.Preconditions);
        Assert.Contains(new FactionOnSide(RohanAndTheEnts.Fangorn, TestSides.Good), anchor.Preconditions);

        int gathered = 0;
        for (ulong seed = 1; seed <= 20; seed++)
        {
            var run = RohanAndTheEnts.PlayUntilRolled(Gather, seed, [.. HostAndKingRide, (Gather, true), ("entmoot-turns-away", false)]);
            if (run.AnchorRolls.SingleOrDefault(r => r.Anchor == Gather) is not { } roll)
            {
                continue;
            }

            gathered++;
            var siege = Assert.Single(run.Chronicle.Entries, e => e.Text.EndsWith("The enemy closes about Hornburg, and the siege begins.", StringComparison.Ordinal));
            Assert.Equal(Math.Max(siege.Tick, run.SideChanges.First(s => s.Faction == RohanAndTheEnts.Fangorn).Tick + 1), roll.Tick);
            var huorns = Assert.Single(run.Armies, a => a.Id == "huorns");
            Assert.Equal((RohanAndTheEnts.Fangorn, 2000, (Position)new AtPlace("helms-dike")), (huorns.Faction, huorns.Strength, huorns.Position));
            var entry = Assert.Single(run.Chronicle.Entries, e => e.Text.EndsWith("The Huorns take the field at Helm's Dike.", StringComparison.Ordinal));
            Assert.Equal([RohanAndTheEnts.Fangorn], entry.KnownTo);
        }

        Assert.InRange(gathered, 18, 20);
    }

    [Fact]
    public void WhileFangornStaysOutOfTheWarTheHuornsNeverComeThoughTheHornburgIsBesieged()
    {
        var leftAlone = RohanAndTheEnts.Scenario with
        {
            Characters = [.. RohanAndTheEnts.Scenario.Characters.Select(c => c.Id is "merry" or "pippin" ? c with { Goals = [] } : c)],
            Armies = [.. RohanAndTheEnts.Scenario.Armies.Where(a => a.Id != "tree-fellers")],
        };

        for (ulong seed = 1; seed <= 10; seed++)
        {
            var run = RohanAndTheEnts.Play(leftAlone, seed, [.. HostAndKingRide, (Gather, true)]);

            Assert.Contains(run.Chronicle.Entries, e => e.Text.EndsWith("The enemy closes about Hornburg, and the siege begins.", StringComparison.Ordinal));
            Assert.DoesNotContain(run.AnchorRolls, r => r.Anchor is Gather or Swallow);
            Assert.NotEqual("isengard-broken", run.EndedBy);
        }
    }

    [Fact]
    public void HelpComesAtDawnOn4MarchAndWhereTheEntmootHasDecidedBy3MarchTheHostIsSwallowedThatDay()
    {
        // The Huorns come only once Fangorn is on the good side, so the host is swallowed on 4 March only where the
        // Entmoot has brought it in by the evening before.
        int decided = 0, swallowed = 0;
        for (ulong seed = 1; seed <= 40; seed++)
        {
            var run = RohanAndTheEnts.PlayUntilTick(seed, 5, [.. HostAndKingRide, (Fords, true), (Seeks, true), (Gather, true), (Dawn, true), (Swallow, true), (Stormed, false), ("entmoot-turns-away", false)]);
            if (run.SideChanges.FirstOrDefault(c => c.Faction == RohanAndTheEnts.Fangorn && c.To == TestSides.Good) is not { Tick: <= 3 })
            {
                continue;
            }

            decided++;
            if (run.AnchorRolls.SingleOrDefault(r => r.Anchor == Swallow) is not { } roll)
            {
                continue;
            }

            swallowed++;
            Assert.Equal("4 March 3019", RohanAndTheEnts.DateOf(roll.Tick));
            Assert.Equal(roll.Tick, Assert.Single(run.AnchorRolls, r => r.Anchor == Dawn).Tick);
            Assert.Equal("gandalf", Assert.Single(run.FieldedArmies, a => a.Id == "westfold-footmen").Leader);
            Assert.DoesNotContain(run.Armies, a => a.Id is "uruk-hai" or "dunlendings");
            Assert.Equal(
                [("uruk-hai", Broken.Removed), ("dunlendings", Broken.Removed)],
                run.BrokenArmies.Where(b => b.Army is "uruk-hai" or "dunlendings").Select(b => (b.Army, b.How)));
        }

        Assert.InRange(decided, 15, 40);
        Assert.InRange(swallowed, decided * 3 / 4, decided);
    }

    [Fact]
    public void WithoutTheHealingTheStormingHasNoEoredsToShakeAndTheChronicleSaysSo()
    {
        var anchor = Assert.Single(RohanAndTheEnts.Scenario.Anchors, a => a.Id == Stormed);
        Assert.Contains(new AdjustArmy("eoreds", 0, -40), anchor.Effects);

        for (ulong seed = 1; seed <= 10; seed++)
        {
            var run = RohanAndTheEnts.PlayUntilRolled(Stormed, seed, ("three-hunters-meet-gandalf", true), ("sarumans-host-marches", true), (Healing, false), (Stormed, true));
            var roll = Assert.Single(run.AnchorRolls, r => r.Anchor == Stormed);

            Assert.Equal("3 March 3019", RohanAndTheEnts.DateOf(roll.Tick));
            var skipped = Assert.Single(run.SkippedEffects);
            Assert.Equal((roll.Tick, Stormed, "eoreds"), (skipped.Tick, skipped.Anchor, skipped.Subject));
            Assert.Contains(run.Chronicle.Entries, e => e.Text == "3 March 3019: The Hornburg is stormed in the night, but Théoden's éoreds can play no part in it.");
            Assert.Equal(CharacterState.Subdued, run.StateOf("theoden"));
        }
    }
}
