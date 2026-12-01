using LotrTactics.Core.Anchors;
using LotrTactics.Core.Decisions;

namespace LotrTactics.Tests.GoldenRuns;

/// <summary>
/// An event with no canonical basis (design §3): in the first night of the siege, Isengard's host storms the Hornburg's
/// gate and walls, and the defenders are driven back in disorder, so the keep is lost before help can come at dawn.
/// </summary>
public class HornburgStormedTests
{
    private const string AnchorId = "hornburg-stormed";

    private const string Dawn = "dawn-at-the-hornburg";

    private static readonly (string, bool)[] HelpWouldCome =
        [("second-battle-of-the-fords", true), ("gandalf-seeks-erkenbrand", true), (Dawn, true)];

    [Fact]
    public void TheStormingHasNoCanonicalBasisSoItStartsNearZeroForFateToRaise()
    {
        var anchor = Assert.Single(HelmsDeep.Scenario.Anchors, a => a.Id == AnchorId);

        Assert.InRange(anchor.Probability, 0.001, 0.05);
        Assert.True(HelmsDeep.Scenario.Fate.CostOf(50) <= HelmsDeep.Scenario.Fate.Budget, "Fate can raise it to an even chance within the budget.");
    }

    [Fact]
    public void ItRollsOnTheFirstNightOfTheSiegeAndOnlyThen()
    {
        var anchor = Assert.Single(HelmsDeep.Scenario.Anchors, a => a.Id == AnchorId);
        Assert.Contains(new BattleAt("hornburg"), anchor.Preconditions);

        for (ulong seed = 1; seed <= 20; seed++)
        {
            var run = HelmsDeep.PlayUntilRolled(AnchorId, seed);
            var roll = Assert.Single(run.AnchorRolls, r => r.Anchor == AnchorId);

            Assert.Equal("3 March 3019", HelmsDeep.DateOf(roll.Tick));
            Assert.Contains(run.Chronicle.Entries, e => e.Tick == roll.Tick && e.Text.Contains("the siege begins", StringComparison.Ordinal));
        }
    }

    [Fact]
    public void WhereItFiresTheDefendersLoseHeartTheHornburgFallsOn4MarchAndNoHelpComesAtDawn()
    {
        for (ulong seed = 1; seed <= 20; seed++)
        {
            var stormed = HelmsDeep.PlayUntilRolled(AnchorId, seed, [.. HelpWouldCome, (AnchorId, true)]);
            var held = HelmsDeep.PlayUntilRolled(AnchorId, seed, [.. HelpWouldCome, (AnchorId, false)]);
            Assert.Equal(Strength(held, "hornburg-garrison") - 200, Strength(stormed, "hornburg-garrison"));
            Assert.Equal(Math.Max(0, Morale(held, "hornburg-garrison") - 50), Morale(stormed, "hornburg-garrison"), precision: 9);
            Assert.Equal(Math.Max(0, Morale(held, "eoreds") - 40), Morale(stormed, "eoreds"), precision: 9);
            Assert.Contains(stormed.Chronicle.ViewOf(HelmsDeep.Isengard), e => e.Text.Contains("storm", StringComparison.Ordinal));

            var run = HelmsDeep.Play(seed, [.. HelpWouldCome, (AnchorId, true)]);
            Assert.Equal(("hornburg-falls", "4 March 3019"), (run.EndedBy, HelmsDeep.DateOf(run.Tick)));
            Assert.DoesNotContain(run.AnchorRolls, r => r.Anchor == Dawn);
        }
    }

    [Fact]
    public void WithoutASiegeOfTheHornburgItIsNeverStormed()
    {
        var stayingHome = HelmsDeep.Scenario with
        {
            Armies = [.. HelmsDeep.Scenario.Armies.Select(a => a.Faction == HelmsDeep.Isengard
                ? a with { Goals = [new HoldPlaceGoal("isengard", 1)] }
                : a)],
        };

        for (ulong seed = 1; seed <= 10; seed++)
        {
            var run = HelmsDeep.Play(stayingHome, seed, (AnchorId, true));

            Assert.DoesNotContain(run.AnchorRolls, r => r.Anchor == AnchorId);
        }
    }

    private static int Strength(Core.Runs.Run run, string army) => Assert.Single(run.Armies, a => a.Id == army).Strength;

    private static double Morale(Core.Runs.Run run, string army) => Assert.Single(run.Armies, a => a.Id == army).Morale;
}
