using LotrTactics.Core.Anchors;
using LotrTactics.Core.Characters;
using LotrTactics.Core.Decisions;
using LotrTactics.Core.Factions;
using LotrTactics.Core.Maps;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Scenarios;

namespace LotrTactics.Tests.GoldenRuns;

/// <summary>
/// Once the Entmoot has brought Fangorn into the war, the Ents march on Isengard behind Treebeard: on 2 March 3019 at the
/// earliest, as in Appendix B, and reaching it the same day by the western eaves. In runs where Fangorn comes to the good
/// side later, they march later. Merry and Pippin, who can't keep up, follow a day behind.
/// </summary>
public class EntsMarchTests
{
    private const string AnchorId = "ents-march";

    [Fact]
    public void TheEntsMarchTheMorningAfterFangornComesToTheGoodSideAnd2MarchAtTheEarliest()
    {
        var anchor = Assert.Single(RohanAndTheEnts.Scenario.Anchors, a => a.Id == AnchorId);
        Assert.Contains(new FactionOnSide(RohanAndTheEnts.Fangorn, TestSides.Good), anchor.Preconditions);
        var at = Assert.Single(anchor.Preconditions.OfType<CharactersAtPlace>());
        Assert.Equal(["treebeard"], at.Characters);
        Assert.Equal("derndingle", at.Place);
        var window = Assert.Single(anchor.Preconditions.OfType<DateWindow>());
        Assert.Equal(("2 March 3019", null), (RohanAndTheEnts.Scenario.Calendar.Format(window.From!.Value), window.To));

        var ticks = new HashSet<int>();
        for (ulong seed = 1; seed <= 100; seed++)
        {
            var run = RohanAndTheEnts.PlayUntilRolled(AnchorId, seed);
            if (run.AnchorRolls.SingleOrDefault(r => r.Anchor == AnchorId) is not { } roll)
            {
                continue;
            }

            var joined = run.SideChanges.First(s => s.Faction == RohanAndTheEnts.Fangorn && s.To == TestSides.Good);
            Assert.Equal(Math.Max(joined.Tick + 1, 2), roll.Tick);
            ticks.Add(roll.Tick);
        }

        Assert.Contains(2, ticks);
        Assert.Contains(3, ticks);
    }

    [Fact]
    public void MarchingTheEntsTakeTheFieldAtDerndingleUnderTreebeardAndComeToIsengardThatDay()
    {
        // In runs where the Entmoot never brings Fangorn into the war, the anchor never rolls.
        int marched = 0;
        for (ulong seed = 1; seed <= 20; seed++)
        {
            var run = RohanAndTheEnts.PlayUntilRolled(AnchorId, seed, (AnchorId, true));
            if (run.AnchorRolls.SingleOrDefault(r => r.Anchor == AnchorId) is not { } roll)
            {
                continue;
            }

            marched++;
            int tick = roll.Tick;
            string date = RohanAndTheEnts.DateOf(tick);

            var ents = Assert.Single(run.FieldedArmies, a => a.Id == "ents");
            Assert.Equal(
                ("The Ents", RohanAndTheEnts.Fangorn, 3000, 100.0, 1m, "treebeard", (Position)new AtPlace("derndingle")),
                (ents.Name, ents.Faction, ents.Strength, ents.Morale, ents.MarchPace, ents.Leader, ents.Position));
            Assert.Equal([new CapturePlaceGoal("isengard", 1)], ents.Goals);
            Assert.Equal(new AtPlace("isengard"), Assert.Single(run.Armies, a => a.Id == "ents").Position);
            Assert.Contains(run.Chronicle.Entries, e => e.Text == $"{date}: The Ents take the field at Derndingle.");
            Assert.Contains(run.Chronicle.Entries, e => e.Text == $"{date}: The Ents march out of Derndingle towards Western Eaves of Fangorn.");
            Assert.Contains(run.Chronicle.Entries, e => e.Text == $"{date}: The Ents come to Isengard.");
            if (run.StateOf("treebeard") != CharacterState.Active)
            {
                continue; // fallen in the fighting at Isengard
            }

            // Gríma, coming to Isengard on 6 March, can be taken there by the Ents and held in Treebeard's company.
            var treebeards = Assert.Single(run.Companies, c => c.Has("treebeard"));
            Assert.Equal("treebeard", treebeards.Members[0]);
            Assert.All(treebeards.Members.Skip(1), m => Assert.Equal(("grima", CharacterState.Subdued), (m, run.StateOf(m))));
            Assert.Equal(("Treebeard", (Position)new AtPlace("isengard")), (treebeards.Name, treebeards.Position));
        }

        Assert.InRange(marched, 10, 20);
    }

    [Fact]
    public void MerryAndPippinAreLeftAtDerndingleAndFollowTheEntsToIsengardTheNextDay()
    {
        // While Treebeard leads Fangorn, that is: the hobbits' sway goal leads to wherever he is.
        (string, bool)[] settled = [(AnchorId, true), ("sarumans-host-marches", true)];
        int marched = 0, followed = 0;
        for (ulong seed = 1; seed <= 30; seed++)
        {
            var marching = RohanAndTheEnts.PlayUntilRolled(AnchorId, seed, settled);
            if (marching.AnchorRolls.SingleOrDefault(r => r.Anchor == AnchorId) is not { } roll || marching.IsOver)
            {
                continue; // the Entmoot never brought Fangorn into the war, or the Ents marched on the run's last day
            }

            marched++;
            int tick = roll.Tick;
            var hobbits = Assert.Single(marching.Companies, c => c.Has("merry"));
            Assert.Equal(["merry", "pippin"], hobbits.Members);
            Assert.Equal(("Merry", (Position)new AtPlace("derndingle")), (hobbits.Name, hobbits.Position));
            Assert.DoesNotContain(marching.Companies, c => c.Name == "Treebeard and the hobbits");

            var run = RohanAndTheEnts.PlayUntilTick(seed, tick + 2, settled);
            if (run.StateOf("merry") == CharacterState.Active)
            {
                followed++;
                var position = Assert.Single(run.Companies, c => c.Has("merry")).Position;
                Assert.True(position == new AtPlace("isengard"), $"Seed {seed}: the Ents marched on tick {tick}, and the hobbits stand at {position} on tick {run.Tick}.");
            }
        }

        Assert.InRange(marched, 15, 30);
        Assert.InRange(followed, marched - 2, marched);
    }

    [Fact]
    public void WhileFangornStaysOutOfTheWarTheEntsNeverMarch()
    {
        // With no hobbits to argue and no Orcs felling at the eaves, nothing moves Fangorn from where it starts.
        var leftAlone = RohanAndTheEnts.Scenario with
        {
            Characters = [.. RohanAndTheEnts.Scenario.Characters.Select(c => c.Id is "merry" or "pippin" ? c with { Goals = [] } : c)],
            Armies = [.. RohanAndTheEnts.Scenario.Armies.Where(a => a.Id != "tree-fellers")],
        };

        for (ulong seed = 1; seed <= 10; seed++)
        {
            var run = RohanAndTheEnts.Play(leftAlone, seed, (AnchorId, true), ("entmoot-turns-away", false));

            Assert.Equal(Side.Neutral, run.SideOfFaction(RohanAndTheEnts.Fangorn));
            Assert.DoesNotContain(run.AnchorRolls, r => r.Anchor == AnchorId);
            Assert.DoesNotContain(run.FieldedArmies, a => a.Id == "ents");
        }
    }
}
