using LotrTactics.Core.Characters;
using LotrTactics.Core.Factions;
using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Scenarios;

namespace LotrTactics.Tests.GoldenRuns;

/// <summary>The sides of the milestone-1 scenario: the Free Peoples are good and Mordor is evil, so their companies meet in encounters.</summary>
public class SidesTests
{
    private static readonly Scenario Scenario = ScenarioFile.Load(RoadToRivendellTests.ScenarioPath);

    [Fact]
    public void TheHobbitsStriderAndGlorfindelAreOnTheGoodSideAndTheNineOnTheEvilSide()
    {
        Assert.All(["frodo", "sam", "merry", "pippin", "strider", "glorfindel"], c => Assert.Equal(TestSides.Good, Scenario.SideOf(c)));
        Assert.All(Milestone.Nine, c => Assert.Equal(TestSides.Evil, Scenario.SideOf(c)));
    }

    [Fact]
    public void InSomeRunsTheBlackRidersFallUponTheHobbitsAndTakeOrKillSomeOfThem()
    {
        string[] riders = ["black-riders", "witch-kings-riders"];
        var runs = Enumerable.Range(1, 100).Select(seed => Run.Complete(Scenario, (ulong)seed)).ToList();

        Assert.Contains(runs, r => r.StateChanges.Any(c => c.To == CharacterState.Subdued && c.By is { } by && riders.Contains(by)));
        Assert.Contains(runs, r => r.StateChanges.Any(c => c.To == CharacterState.Killed && c.By is { } by && riders.Contains(by)));
        Assert.Contains(runs, r => r.StateChanges.Count == 0);
    }
}
