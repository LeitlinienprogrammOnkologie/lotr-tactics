using LotrTactics.Core.Anchors;
using LotrTactics.Core.Decisions;
using LotrTactics.Core.Maps;

namespace LotrTactics.Tests.GoldenRuns;

/// <summary>
/// On 1 March 3019 (Appendix B), Aragorn, Legolas and Gimli meet Gandalf the White in the eaves of Fangorn. They join
/// him, and he turns to rousing Rohan, so the four ride for Edoras that day.
/// </summary>
public class ThreeHuntersMeetGandalfTests
{
    private const string AnchorId = "three-hunters-meet-gandalf";

    private const string Healing = "gandalf-heals-theoden";

    private static readonly string[] Hunters = ["aragorn", "legolas", "gimli"];

    [Fact]
    public void TheyMeetOnTheMorningOf1MarchAtTheEdgeOfFangorn()
    {
        var anchor = Assert.Single(RohanAndTheEnts.Scenario.Anchors, a => a.Id == AnchorId);
        Assert.Contains(anchor.Preconditions, p => p is CharactersAtPlace { Place: "edge-of-fangorn" } at && at.Characters.SequenceEqual(["gandalf", .. Hunters]));

        for (ulong seed = 1; seed <= 20; seed++)
        {
            var run = RohanAndTheEnts.PlayUntilRolled(AnchorId, seed);

            Assert.Equal("1 March 3019", RohanAndTheEnts.DateOf(Assert.Single(run.AnchorRolls, r => r.Anchor == AnchorId).Tick));
        }
    }

    [Fact]
    public void WhereTheyMeetTheThreeJoinGandalfWhoMeansToSwayRohanAndTheyRideForEdorasThatDay()
    {
        for (ulong seed = 1; seed <= 10; seed++)
        {
            var run = RohanAndTheEnts.PlayUntilTick(seed, 2, (AnchorId, true));

            var gandalfs = Assert.Single(run.Companies, c => c.Has("gandalf"));
            Assert.Equal(["gandalf", .. Hunters], gandalfs.Members);
            Assert.Equal(new OnRoute("edge-of-fangorn-edoras", "edge-of-fangorn", "edoras", 1), gandalfs.Position);
            Assert.Equal([new SwayFactionGoal(RohanAndTheEnts.Rohan, 1)], run.GoalsOf("gandalf"));
            Assert.All(Hunters, hunter => Assert.Equal([new ReachPlaceGoal("edoras", 1)], run.GoalsOf(hunter)));
            var meeting = Assert.Single(run.Chronicle.Entries, e => e.Text.Contains("Gandalf has come back to them", StringComparison.Ordinal));
            Assert.Equal("1 March 3019", meeting.Date);
            Assert.Equal([RohanAndTheEnts.FreePeoples], meeting.KnownTo);
            Assert.Contains(run.Chronicle.Entries, e => e.Date == "1 March 3019" && e.Text.EndsWith("Gandalf set out from Edge of Fangorn, making for Edoras.", StringComparison.Ordinal));
        }
    }

    [Fact]
    public void TheFourComeToEdorasOn2March()
    {
        for (ulong seed = 1; seed <= 10; seed++)
        {
            var run = RohanAndTheEnts.PlayUntilTick(seed, 3, (AnchorId, true), (Healing, false));

            Assert.Equal(new AtPlace("edoras"), Assert.Single(run.Companies, c => c.Has("gandalf")).Position);
            Assert.Contains(run.Chronicle.Entries, e => e.Date == "2 March 3019" && e.Text.EndsWith("Edoras is reached by Gandalf.", StringComparison.Ordinal));
        }
    }

    [Fact]
    public void WhereTheyDoNotMeetGandalfWaitsInTheEavesAndNeverComesToHealTheKing()
    {
        for (ulong seed = 1; seed <= 10; seed++)
        {
            var run = RohanAndTheEnts.Play(seed, (AnchorId, false));

            Assert.Equal(new AtPlace("edge-of-fangorn"), Assert.Single(run.Companies, c => c.Has("gandalf")).Position);
            Assert.DoesNotContain(run.AnchorRolls, r => r.Anchor == Healing);
            Assert.Equal("grima", run.DominatorOf("theoden"));
        }
    }
}
