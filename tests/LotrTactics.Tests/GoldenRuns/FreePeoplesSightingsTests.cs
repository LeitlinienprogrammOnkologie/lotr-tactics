using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;

namespace LotrTactics.Tests.GoldenRuns;

/// <summary>
/// In the milestone-1 scenario the hunted learn where their hunters are the same way the hunters learn where they are:
/// through detection contests (design §9), which give the Free Peoples sightings of the Black Riders. A cautious
/// character weighs only these beliefs, never where the riders truly are (ADR-0002).
/// </summary>
public class FreePeoplesSightingsTests
{
    private const string FreePeoples = "free-peoples";

    private const string Mordor = "mordor";

    [Fact]
    public void TheFreePeoplesSightTheBlackRidersThroughTheSameDetectionContests()
    {
        var scenario = ScenarioFile.Load(RoadToRivendellTests.ScenarioPath);
        var riders = Assert.Single(scenario.Companies, c => c.Members.All(m => scenario.FactionOf(m) == Mordor));

        var runs = Enumerable.Range(1, 20).Select(seed => Run.Complete(scenario, (ulong)seed)).ToList();

        var sighted = runs.Where(run => run.BeliefsOf(FreePeoples).WhereIsCompany(riders.Id) is not null).ToList();
        Assert.NotEmpty(sighted);
        foreach (var run in sighted)
        {
            var beliefs = run.BeliefsOf(FreePeoples);
            Assert.All(riders.Members, rider => Assert.Equal(beliefs.WhereIsCompany(riders.Id), beliefs.WhereIs(rider)));
            Assert.Contains(run.Chronicle.ViewOf(FreePeoples), e => e.Text.Contains(riders.Name, StringComparison.Ordinal));
        }
    }
}
