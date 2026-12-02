using LotrTactics.Core.Anchors;
using LotrTactics.Core.Characters;
using LotrTactics.Core.Decisions;
using LotrTactics.Core.Factions;
using LotrTactics.Core.Maps;
using LotrTactics.Core.Runs;
using LotrTactics.Tests.Scenarios;

namespace LotrTactics.Tests.GoldenRuns;

/// <summary>
/// The Huorns of Fangorn: in the night after the siege of the Hornburg begins, a wood that was not there before stands
/// at the mouth of the Deeping-coomb, by Helm's Dike, and once help has come at dawn, the broken army flees into it and
/// is never seen again.
/// </summary>
public class HuornsTests
{
    private const string Gather = "huorns-gather";

    private const string Dawn = "dawn-at-the-hornburg";

    private const string Swallow = "huorns-swallow-the-host";

    private static readonly (string, bool)[] HelpComes =
        [("second-battle-of-the-fords", true), ("gandalf-seeks-erkenbrand", true), (Gather, true), (Dawn, true)];

    [Fact]
    public void TheHuornsGatherOnTheFirstDayOfTheSiegeOfTheHornburg()
    {
        var anchor = Assert.Single(HelmsDeep.Scenario.Anchors, a => a.Id == Gather);
        Assert.Contains(new BattleAt("hornburg"), anchor.Preconditions);

        for (ulong seed = 1; seed <= 20; seed++)
        {
            var run = HelmsDeep.PlayUntilRolled(Gather, seed);
            var roll = Assert.Single(run.AnchorRolls, r => r.Anchor == Gather);

            var siege = Assert.Single(run.Chronicle.Entries, e => e.Text.Contains("the siege begins", StringComparison.Ordinal));
            Assert.Equal(siege.Tick, roll.Tick);
        }
    }

    [Fact]
    public void WhereTheyGatherTheHuornsStandAtHelmsDikeOnTheGoodSideUnknownToEitherArmy()
    {
        var fangorn = Assert.Single(HelmsDeep.Scenario.Factions, f => f.Id == HelmsDeep.Fangorn);
        Assert.Equal(TestSides.Good, HelmsDeep.Scenario.StartingSideOf(fangorn.Id));
        Assert.Empty(fangorn.Members);

        for (ulong seed = 1; seed <= 10; seed++)
        {
            var run = HelmsDeep.PlayUntilRolled(Gather, seed, (Gather, true));
            var roll = Assert.Single(run.AnchorRolls, r => r.Anchor == Gather);

            var huorns = Assert.Single(run.Armies, a => a.Id == "huorns");
            Assert.Equal((HelmsDeep.Fangorn, new AtPlace("helms-dike") as Position, (string?)null), (huorns.Faction, huorns.Position, huorns.Leader));
            Assert.Equal("helms-dike", Assert.IsType<HoldPlaceGoal>(Assert.Single(huorns.Goals)).Place);
            var entry = Assert.Single(run.Chronicle.Entries, e => e.Tick == roll.Tick && e.Text.Contains("Huorns appear", StringComparison.Ordinal));
            Assert.Equal([HelmsDeep.Fangorn], entry.KnownTo);
        }
    }

    [Fact]
    public void WithoutASiegeOfTheHornburgTheHuornsNeverGather()
    {
        // Isengard's army keeps to its own walls, so the Hornburg is never besieged.
        var stayingHome = HelmsDeep.Scenario with
        {
            Armies = [.. HelmsDeep.Scenario.Armies.Select(a => a.Faction == HelmsDeep.Isengard
                ? a with { Goals = [new HoldPlaceGoal("isengard", 1)] }
                : a)],
        };

        for (ulong seed = 1; seed <= 10; seed++)
        {
            var run = HelmsDeep.Play(stayingHome, seed, (Gather, true));

            Assert.DoesNotContain(run.AnchorRolls, r => r.Anchor == Gather);
            Assert.DoesNotContain(run.Armies, a => a.Id == "huorns");
        }
    }

    [Fact]
    public void TheHostIsSwallowedOnTheDayHelpComesIfTheHuornsHaveGatheredAndTheHornburgStillStands()
    {
        var anchor = Assert.Single(HelmsDeep.Scenario.Anchors, a => a.Id == Swallow);
        Assert.Contains(new AnchorFired(Gather), anchor.Preconditions);
        Assert.Contains(new AnchorFired(Dawn), anchor.Preconditions);
        Assert.Contains(new BattleAt("hornburg"), anchor.Preconditions);

        int rolled = 0;
        for (ulong seed = 1; seed <= 20; seed++)
        {
            var run = HelmsDeep.PlayUntilRolled(Swallow, seed, HelpComes);
            if (run.AnchorRolls.SingleOrDefault(r => r.Anchor == Swallow) is not { } roll)
            {
                continue;
            }

            rolled++;
            Assert.Equal(Assert.Single(run.AnchorRolls, r => r.Anchor == Dawn).Tick, roll.Tick);
        }

        Assert.InRange(rolled, 15, 20);
    }

    [Fact]
    public void WhereTheHostIsSwallowedItIsGoneFromTheWarAndTheHornburgHoldsThatDay()
    {
        int swallowed = 0;
        for (ulong seed = 1; seed <= 20; seed++)
        {
            var run = HelmsDeep.Play(seed, [.. HelpComes, (Swallow, true)]);
            if (run.AnchorRolls.SingleOrDefault(r => r.Anchor == Swallow) is not { } roll)
            {
                continue;
            }

            swallowed++;
            Assert.Equal(("hornburg-holds", roll.Tick), (run.EndedBy, run.Tick));
            Assert.DoesNotContain(run.Armies, a => a.Faction == HelmsDeep.Isengard);
            Assert.Equal(
                [("uruk-hai", Broken.Removed, roll.Tick), ("dunlendings", Broken.Removed, roll.Tick)],
                run.BrokenArmies.Where(b => b.Faction == HelmsDeep.Isengard).Select(b => (b.Army, b.How, b.Tick)));
            Assert.Contains(run.Chronicle.Entries, e => e.Tick == roll.Tick && e.Text.Contains("The fighting at Hornburg is over", StringComparison.Ordinal));
            if (run.StateOf("theoden") == CharacterState.Active)
            {
                Assert.Equal("isengard", Assert.IsType<ReachPlaceGoal>(Assert.Single(run.GoalsOf("theoden"))).Place);
            }

            var entry = Assert.Single(run.Chronicle.Entries, e => e.Tick == roll.Tick && e.Text.Contains("Huorns are waiting", StringComparison.Ordinal));
            Assert.Equal([HelmsDeep.Rohan, HelmsDeep.FreePeoples, HelmsDeep.Isengard], entry.KnownTo);
        }

        Assert.InRange(swallowed, 15, 20);
    }

    [Fact]
    public void WithoutTheHuornsOrWithoutHelpAtDawnTheHostIsNeverSwallowed()
    {
        for (ulong seed = 1; seed <= 20; seed++)
        {
            var noWood = HelmsDeep.Play(seed, ("second-battle-of-the-fords", true), ("gandalf-seeks-erkenbrand", true), (Gather, false), (Dawn, true), (Swallow, true));
            var noHelp = HelmsDeep.Play(seed, (Gather, true), (Dawn, false), (Swallow, true));

            Assert.DoesNotContain(noWood.AnchorRolls, r => r.Anchor == Swallow);
            Assert.DoesNotContain(noHelp.AnchorRolls, r => r.Anchor == Swallow);
            Assert.NotEqual("hornburg-holds", noHelp.EndedBy);
        }
    }

    [Fact]
    public void FatePlacementsOnTheHuornsMoveHowOftenTheHornburgHolds()
    {
        // User story 3: raising or lowering the Huorns makes it more or less likely that Isengard's army is caught.
        double Held(params (string Anchor, bool Fires)[] settled) =>
            Enumerable.Range(1, 200).Count(seed => HelmsDeep.Play((ulong)seed, settled).EndedBy == "hornburg-holds") / 200.0;

        double asItStands = Held();
        double withTheWood = Held((Gather, true));
        double withoutIt = Held((Gather, false));

        Assert.True(withTheWood > asItStands + 0.03, $"With the Huorns raised, the Hornburg held in {withTheWood:P0} of runs, against {asItStands:P0}.");
        Assert.True(withoutIt < asItStands - 0.3, $"With the Huorns lowered, the Hornburg held in {withoutIt:P0} of runs, against {asItStands:P0}.");
    }
}
