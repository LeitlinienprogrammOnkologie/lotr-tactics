using LotrTactics.Core.Decisions;
using LotrTactics.Core.Maps;

namespace LotrTactics.Tests.GoldenRuns;

/// <summary>
/// The milestone's first anchor, the Black Riders in the Shire. When the hobbits come to Crickhollow, they hear that the
/// riders watch the Brandywine Bridge, which turns them into the Old Forest, and the four riders waiting at Hobbiton hear
/// where Frodo has gone and take up the hunt.
/// </summary>
public class BlackRidersInTheShireTests
{
    private const string AnchorId = "black-riders-in-the-shire";

    private static readonly string[] ShireRiders = ["black-rider-1", "black-rider-2", "black-rider-3", "black-rider-4"];

    [Fact]
    public void TheAnchorRollsOnTheDayFrodoComesToCrickhollowIfThatIsBeforeOctober()
    {
        int rolled = 0;
        for (ulong seed = 1; seed <= 100; seed++)
        {
            var run = Milestone.PlayUntilRolled(AnchorId, seed);
            if (run.AnchorRolls.SingleOrDefault(r => r.Anchor == AnchorId) is not { } roll)
            {
                continue;
            }

            rolled++;
            var day = run.Chronicle.Entries.Where(e => e.Tick == roll.Tick).ToList();
            Assert.Contains(day, e => e.Text.EndsWith(": Frodo and his companions come to Crickhollow.", StringComparison.Ordinal));
            Assert.True(Milestone.Scenario.Calendar.Parse(day[0].Date) <= Milestone.Scenario.Calendar.Parse("1 October 3018"));
        }

        Assert.InRange(rolled, 90, 100);
    }

    [Fact]
    public void WordThatRidersWatchTheBridgeTurnsTheHobbitsIntoTheOldForest()
    {
        for (ulong seed = 1; seed <= 20; seed++)
        {
            var word = Milestone.PlayUntilRolled(AnchorId, seed, (AnchorId, true));
            var noWord = Milestone.PlayUntilRolled(AnchorId, seed, (AnchorId, false));
            word.SimulateTick();
            noWord.SimulateTick();

            Assert.Contains("Frodo and his companions set out from Crickhollow, making for Old Forest.", Milestone.Texts(word));
            Assert.Contains("Frodo and his companions set out from Crickhollow, making for Brandywine Bridge.", Milestone.Texts(noWord));
        }
    }

    [Fact]
    public void WhereItFiresTheFreePeoplesBelieveTheRidersAreAtTheBridgeAndMordorThatFrodoIsAtCrickhollow()
    {
        var run = Milestone.PlayUntilRolled(AnchorId, seed: 1, (AnchorId, true));

        Assert.All(ShireRiders, r => Assert.Equal(new AtPlace("brandywine-bridge"), run.BeliefsOf(Milestone.FreePeoples).WhereIs(r)!.Position));
        Assert.Equal(new AtPlace("crickhollow"), run.BeliefsOf(Milestone.Mordor).WhereIs("frodo")!.Position);
    }

    [Fact]
    public void WhereItFiresTheRidersAtHobbitonTakeUpTheHuntAndRideTowardsBuckland()
    {
        var run = Milestone.PlayUntilRolled(AnchorId, seed: 1, (AnchorId, true));
        var waiting = Milestone.PlayUntilRolled(AnchorId, seed: 1, (AnchorId, false));
        run.SimulateTick();
        waiting.SimulateTick();

        Assert.All(ShireRiders, r => Assert.Equal("one-ring", Assert.IsType<HuntItemGoal>(Assert.Single(run.GoalsOf(r))).Item));
        Assert.Contains("The Black Riders set out from Hobbiton, making for Woodhall.", Milestone.Texts(run));
        Assert.All(ShireRiders, r => Assert.Equal([new ReachPlaceGoal("hobbiton", 1)], waiting.GoalsOf(r)));
        Assert.DoesNotContain(Milestone.Texts(waiting), t => t.StartsWith("The Black Riders set out", StringComparison.Ordinal));
    }
}
