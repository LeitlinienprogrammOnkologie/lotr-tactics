using LotrTactics.Core.Anchors;
using LotrTactics.Core.Characters;
using LotrTactics.Core.Decisions;
using LotrTactics.Core.Maps;

namespace LotrTactics.Tests.GoldenRuns;

/// <summary>
/// On 2 March 3019 (Appendix B), Gandalf comes to Edoras and heals Théoden: the king is free of Gríma's hold, Éomer is
/// set free, the éoreds are called out to ride with the king and his company for the Hornburg, and Gríma flees for
/// Isengard.
/// </summary>
public class GandalfHealsTheodenTests
{
    private const string AnchorId = "gandalf-heals-theoden";

    private const string Meeting = "three-hunters-meet-gandalf";

    private static readonly string[] KingsCompany = ["theoden", "hama", "eomer", "gandalf", "aragorn", "legolas", "gimli"];

    [Fact]
    public void GandalfHealsTheKingOnTheEveningOf2MarchWhenHeComesToEdoras()
    {
        var anchor = Assert.Single(RohanAndTheEnts.Scenario.Anchors, a => a.Id == AnchorId);
        var at = Assert.Single(anchor.Preconditions.OfType<CharactersAtPlace>());
        Assert.Equal(["gandalf"], at.Characters);
        Assert.Equal("edoras", at.Place);

        for (ulong seed = 1; seed <= 20; seed++)
        {
            var run = RohanAndTheEnts.PlayUntilRolled(AnchorId, seed, (Meeting, true));

            Assert.Equal("2 March 3019", RohanAndTheEnts.DateOf(Assert.Single(run.AnchorRolls, r => r.Anchor == AnchorId).Tick));
        }
    }

    [Fact]
    public void WhereHeHealsHimTheKingIsFreeAndRestoredAndHisCompanyAndTheEoredsAreForTheHornburg()
    {
        for (ulong seed = 1; seed <= 10; seed++)
        {
            var run = RohanAndTheEnts.PlayUntilTick(seed, 3, (Meeting, true), (AnchorId, true));

            Assert.Equal((CharacterState.Active, (string?)null), (run.StateOf("theoden"), run.DominatorOf("theoden")));
            Assert.Equal(new Pools(Will: 80, Hope: 75), run.PoolsOf("theoden"));
            Assert.Contains(run.Chronicle.Entries, e => e.Text == "2 March 3019: The hold of Gríma is broken, and Théoden is master of himself again.");
            var kings = Assert.Single(run.Companies, c => c.Has("theoden"));
            Assert.Equal(KingsCompany.Order(StringComparer.Ordinal), kings.Members.Order(StringComparer.Ordinal));
            Assert.Equal(new AtPlace("edoras"), kings.Position);
            Assert.All(KingsCompany, member => Assert.Equal([new ProtectPlaceGoal("hornburg", 1)], run.GoalsOf(member)));
            Assert.Equal([new ReachPlaceGoal("isengard", 1)], run.GoalsOf("grima"));

            var eoreds = Assert.Single(run.Armies, a => a.Id == "eoreds");
            Assert.Equal(
                ("Théoden's éoreds", RohanAndTheEnts.Rohan, 1000, 90.0, 0.75m, "theoden", (Position)new AtPlace("edoras")),
                (eoreds.Name, eoreds.Faction, eoreds.Strength, eoreds.Morale, eoreds.MarchPace, eoreds.Leader, eoreds.Position));
            Assert.Equal([new ProtectPlaceGoal("hornburg", 4)], eoreds.Goals);
            var healing = Assert.Single(run.Chronicle.Entries, e => e.Text.Contains("Gandalf comes before the king", StringComparison.Ordinal));
            Assert.Equal([RohanAndTheEnts.Rohan, RohanAndTheEnts.FreePeoples, RohanAndTheEnts.Isengard], healing.KnownTo);
        }
    }

    [Fact]
    public void TheKingAndTheEoredsRideOn3MarchAndComeToTheHornburgOn4March()
    {
        int arrived = 0;
        for (ulong seed = 1; seed <= 20; seed++)
        {
            var run = RohanAndTheEnts.PlayUntilTick(seed, 5, (Meeting, true), (AnchorId, true));

            Assert.Contains(run.Chronicle.Entries, e => e.Text == "3 March 3019: Théoden's éoreds march out of Edoras towards Westfold.");
            if (run.Armies.SingleOrDefault(a => a.Id == "eoreds") is { Position: AtPlace { Place: "hornburg" } })
            {
                arrived++;
                Assert.Contains(run.Chronicle.Entries, e => e.Text == "4 March 3019: Théoden's éoreds come to Hornburg.");
            }
        }

        Assert.InRange(arrived, 16, 20);
    }

    [Fact]
    public void GrimaFleesEdorasBeforeTheEoredsCanFallUponHim()
    {
        for (ulong seed = 1; seed <= 100; seed++)
        {
            var run = RohanAndTheEnts.PlayUntilTick(seed, 4, (Meeting, true), (AnchorId, true));

            Assert.Equal(CharacterState.Active, run.StateOf("grima"));
            Assert.NotEqual(new AtPlace("edoras"), Assert.Single(run.Companies, c => c.Has("grima")).Position);
            Assert.Contains(run.Chronicle.Entries, e => e.Text == "3 March 3019: Gríma set out from Edoras, making for Westfold.");
        }
    }

    [Fact]
    public void WithoutTheHealingTheKingStaysUnderGrimasHoldAndNoEoredsRide()
    {
        for (ulong seed = 1; seed <= 10; seed++)
        {
            var run = RohanAndTheEnts.Play(seed, (Meeting, true), (AnchorId, false));

            Assert.Equal("grima", run.DominatorOf("theoden"));
            Assert.DoesNotContain(run.FieldedArmies, a => a.Id == "eoreds");
            Assert.Equal([new SwayFactionGoal(RohanAndTheEnts.Rohan, 1)], run.GoalsOf("gandalf"));
        }
    }
}
