using LotrTactics.Core.Incidents;
using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;

namespace LotrTactics.Tests.GoldenRuns;

/// <summary>
/// In the milestone-1 scenario the hunted learn where their hunters are the same way the hunters learn where they are:
/// through detection contests (design §9), which give the Free Peoples sightings of the Black Riders. A cautious
/// character weighs only these beliefs, never where the riders truly are (ADR-0002). Incidents are held off: one can
/// also tell the Free Peoples where the riders are (design §4.1), in an entry of its own that need not name them.
/// </summary>
public class FreePeoplesSightingsTests
{
    private const string FreePeoples = "free-peoples";

    private const string Mordor = "mordor";

    [Fact]
    public void TheFreePeoplesSightTheBlackRidersThroughTheSameDetectionContests()
    {
        var scenario = ScenarioFile.Load(RoadToRivendellTests.ScenarioPath) with { Incidents = IncidentRules.None };
        var companies = scenario.Companies.Where(c => c.Members.All(m => scenario.FactionOf(m) == Mordor)).ToList();
        Assert.NotEmpty(companies);

        var runs = Enumerable.Range(1, 100).Select(seed => Run.Complete(scenario, (ulong)seed)).ToList();

        // Only runs in which the riders stay together: a rider taken by the hobbits and escaping rides on alone.
        var sighted = runs
            .SelectMany(run => companies.Select(riders => (Run: run, Riders: riders)))
            .Where(s => s.Run.BeliefsOf(FreePeoples).WhereIsCompany(s.Riders.Id) is not null)
            .Where(s => !s.Run.StateChanges.Any(c => s.Riders.Members.Contains(c.Character, StringComparer.Ordinal)))
            .ToList();
        Assert.NotEmpty(sighted);
        foreach (var (run, riders) in sighted)
        {
            // Each rider is believed where the company was last seen, or somewhere an anchor planted later.
            var beliefs = run.BeliefsOf(FreePeoples);
            var seen = beliefs.WhereIsCompany(riders.Id)!;
            Assert.All(riders.Members, rider => Assert.True(beliefs.WhereIs(rider) == seen || beliefs.WhereIs(rider)!.Tick > seen.Tick));
            Assert.Contains(run.Chronicle.ViewOf(FreePeoples), e => e.Text.Contains(riders.Name, StringComparison.Ordinal));
        }
    }
}
