using LotrTactics.Core.Anchors;
using LotrTactics.Core.Characters;
using LotrTactics.Core.Factions;
using LotrTactics.Core.Items;
using LotrTactics.Core.Maps;
using LotrTactics.Tests.Scenarios;

namespace LotrTactics.Tests.GoldenRuns;

/// <summary>
/// The Ford of Bruinen, where the chase that Weathertop started ends. With Glorfindel there, the river may rise against
/// the Nine and carry Frodo on to Rivendell. If it doesn't, the Nine may overtake him at the Ford, and their command,
/// on top of the wound from Weathertop, breaks his will, so the Ring is lost.
/// </summary>
public class FordOfBruinenTests
{
    private const string Weathertop = "weathertop";

    private const string Glorfindel = "glorfindels-ride";

    private const string Ford = "ford-of-bruinen";

    private const string Nine = "the-nine-at-the-ford";

    [Fact]
    public void TheFordFollowsWeathertopAndNeedsGlorfindelThereAndTheNineComeOnlyIfTheRiverDidNotRise()
    {
        var ford = Assert.Single(Milestone.Scenario.Anchors, a => a.Id == Ford);
        var nine = Assert.Single(Milestone.Scenario.Anchors, a => a.Id == Nine);
        Assert.Equal(1, Milestone.Scenario.Anchors.ToList().IndexOf(nine) - Milestone.Scenario.Anchors.ToList().IndexOf(ford));

        Assert.Equal(
            [new CharactersAtPlace(["frodo", "glorfindel"], "ford-of-bruinen"), new AnchorFired(Weathertop)],
            ford.Preconditions,
            new PreconditionComparer());
        Assert.Equal(
            [new CharactersAtPlace(["frodo"], "ford-of-bruinen"), new AnchorFired(Weathertop), new AnchorNotFired(Ford)],
            nine.Preconditions,
            new PreconditionComparer());
    }

    [Fact]
    public void TheNineOvertakingFrodoHasNoCanonicalBasisSoItStartsNearZeroForFateToRaise()
    {
        // Design §3: an event with no canonical basis is an anchor with a near-zero base probability that Fate can raise.
        var nine = Assert.Single(Milestone.Scenario.Anchors, a => a.Id == Nine);

        Assert.InRange(nine.Probability, 0.001, 0.05);
        Assert.True(Milestone.Scenario.Fate.CostOf(50) <= Milestone.Scenario.Fate.Budget, "Fate can raise it to an even chance within the budget.");
    }

    [Fact]
    public void WhereTheRiverRisesFrodoComesToRivendellThatDayAndTheRunEndsThere()
    {
        int reached = 0;
        for (ulong seed = 1; seed <= 30; seed++)
        {
            var run = Milestone.Play(seed, (Weathertop, true), (Glorfindel, true), (Ford, true));
            if (run.AnchorRolls.SingleOrDefault(r => r.Anchor == Ford) is not { } roll)
            {
                continue;
            }

            reached++;
            Assert.True(roll.Fired);
            Assert.Equal(("frodo-reaches-rivendell", roll.Tick), (run.EndedBy, run.Tick));
            Assert.Equal(new AtPlace("rivendell"), Assert.Single(run.Companies, c => c.Members.Contains("frodo")).Position);
            Assert.DoesNotContain(run.AnchorRolls, r => r.Anchor == Nine);
        }

        Assert.InRange(reached, 10, 30);
    }

    [Fact]
    public void WhereTheNineOvertakeFrodoAtTheFordTheirCommandBreaksHisWillAndTheRingIsLost()
    {
        int overtaken = 0;
        for (ulong seed = 1; seed <= 30; seed++)
        {
            var run = Milestone.Play(seed, (Weathertop, true), (Glorfindel, true), (Ford, false), (Nine, true));
            if (run.AnchorRolls.SingleOrDefault(r => r.Anchor == Nine) is not { } roll)
            {
                continue;
            }

            overtaken++;
            Assert.Contains(run.AnchorRolls, r => r.Anchor == Ford && !r.Fired && r.Tick == roll.Tick);
            Assert.Equal(("ring-lost", roll.Tick), (run.EndedBy, run.Tick));
            Assert.Equal([new ItemClaim(roll.Tick, "one-ring", "frodo")], run.Claims);
            Assert.Equal((CharacterState.Corrupted, TestSides.Evil), (run.StateOf("frodo"), run.SideOf("frodo")));
        }

        Assert.InRange(overtaken, 10, 30);
    }

    [Fact]
    public void WithoutGlorfindelTheRiverCannotRiseAndTheNineMayOvertakeFrodo()
    {
        int overtaken = 0;
        for (ulong seed = 1; seed <= 30; seed++)
        {
            var run = Milestone.Play(seed, (Weathertop, true), (Glorfindel, false), (Nine, true));

            Assert.DoesNotContain(run.AnchorRolls, r => r.Anchor == Ford);
            overtaken += run.AnchorRolls.Any(r => r.Anchor == Nine) ? 1 : 0;
        }

        Assert.InRange(overtaken, 10, 30);
    }

    [Fact]
    public void WithoutWeathertopNoOneChasesFrodoToTheFordAndHeWalksOnToRivendell()
    {
        int walked = 0;
        for (ulong seed = 1; seed <= 30; seed++)
        {
            var run = Milestone.Play(seed, (Weathertop, false));

            Assert.DoesNotContain(run.AnchorRolls, r => r.Anchor is Ford or Nine);
            if (Milestone.Texts(run).Contains("Frodo and his companions come to Ford of Bruinen."))
            {
                walked++;
                Assert.Equal("frodo-reaches-rivendell", run.EndedBy);
            }
        }

        Assert.InRange(walked, 10, 30);
    }

    [Fact]
    public void RaisingTheNineAtTheFordRaisesHowOftenTheRingIsLost()
    {
        // Left near zero, the Nine hardly ever overtake Frodo. Fate making them certain loses the Ring wherever the flood
        // fails to come, so the share lost rises.
        double Lost(params (string Anchor, bool Fires)[] settled) =>
            Enumerable.Range(1, 200).Count(seed => Milestone.Play((ulong)seed, settled).EndedBy == "ring-lost") / 200.0;

        double asItStands = Lost();
        double withTheNine = Lost((Nine, true));

        Assert.True(withTheNine > asItStands + 0.03, $"With the Nine raised, the Ring was lost in {withTheNine:P0} of runs, against {asItStands:P0}.");
    }

    /// <summary>Compares preconditions by kind and content, since a list of characters compares by reference.</summary>
    private sealed class PreconditionComparer : IEqualityComparer<AnchorPrecondition>
    {
        public bool Equals(AnchorPrecondition? x, AnchorPrecondition? y) =>
            (x, y) switch
            {
                (CharactersAtPlace a, CharactersAtPlace b) => a.Place == b.Place && a.Characters.SequenceEqual(b.Characters),
                _ => object.Equals(x, y),
            };

        public int GetHashCode(AnchorPrecondition obj) => 0;
    }
}
