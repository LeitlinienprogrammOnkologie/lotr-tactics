using LotrTactics.Core.Decisions;
using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;

namespace LotrTactics.Tests.GoldenRuns;

/// <summary>
/// The Nazgûl in the milestone-1 scenario: Black Riders of the Mordor faction, riding as a company with a goal to hunt
/// the Ring-bearer, Frodo, on Mordor's beliefs. Everything about them is scenario data (ADR-0005).
/// </summary>
public class BlackRidersTests
{
    private const string Mordor = "mordor";

    private static readonly Scenario Scenario = ScenarioFile.Load(RoadToRivendellTests.ScenarioPath);

    [Fact]
    public void TheBlackRidersRideTogetherForMordorAndEachHuntsFrodo()
    {
        var mordor = Assert.Single(Scenario.Factions, f => f.Id == Mordor);
        Assert.NotEmpty(mordor.Members);

        var riders = Assert.Single(Scenario.Companies, c => c.Members.Intersect(mordor.Members).Any());
        Assert.Equal(mordor.Members, riders.Members);
        Assert.All(riders.Members, rider =>
        {
            var hunt = Assert.IsType<HuntGoal>(Assert.Single(Scenario.Character(rider).Goals));
            Assert.Equal("frodo", hunt.Character);
        });
    }

    [Fact]
    public void MordorsViewOfTheChronicleFollowsTheRiders()
    {
        var riders = Assert.Single(Scenario.Companies, c => c.Members.All(m => Scenario.FactionOf(m) == Mordor));

        for (ulong seed = 1; seed <= 20; seed++)
        {
            var run = Run.Complete(Scenario, seed);

            Assert.Contains(run.Chronicle.ViewOf(Mordor), e => e.Text.Contains(riders.Name, StringComparison.Ordinal));
        }
    }
}
