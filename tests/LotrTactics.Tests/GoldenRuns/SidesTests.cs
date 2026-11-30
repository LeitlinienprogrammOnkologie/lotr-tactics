using LotrTactics.Core.Characters;
using LotrTactics.Core.Factions;
using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;

namespace LotrTactics.Tests.GoldenRuns;

/// <summary>The sides of the milestone-1 scenario: the Free Peoples are good and Mordor is evil, so their companies fight.</summary>
public class SidesTests
{
    private static readonly Scenario Scenario = ScenarioFile.Load(RoadToRivendellTests.ScenarioPath);

    [Fact]
    public void TheHobbitsAndStriderAreOnTheGoodSideAndTheBlackRidersOnTheEvilSide()
    {
        Assert.All(["frodo", "sam", "merry", "pippin", "strider"], c => Assert.Equal(Side.Good, Scenario.SideOf(c)));
        Assert.All(["black-rider-1", "black-rider-2"], c => Assert.Equal(Side.Evil, Scenario.SideOf(c)));
    }

    [Fact]
    public void InSomeRunsTheBlackRidersFallUponTheHobbitsAndTakeOrKillSomeOfThem()
    {
        var runs = Enumerable.Range(1, 100).Select(seed => Run.Complete(Scenario, (ulong)seed)).ToList();

        Assert.Contains(runs, r => r.StateChanges.Any(c => c.To == CharacterState.Subdued && c.By == "black-riders"));
        Assert.Contains(runs, r => r.StateChanges.Any(c => c.To == CharacterState.Killed && c.By == "black-riders"));
        Assert.Contains(runs, r => r.StateChanges.Count == 0);
    }
}
