using LotrTactics.Core.Maps;
using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Build;

namespace LotrTactics.Tests.GoldenRuns;

/// <summary>
/// The milestone-2 scenario, tests/LotrTactics.Tests/Fixtures/helms-deep/scenarios/helms-deep.json: the war in the Westfold from 2 March 3019, when Théoden
/// rides west from Edoras (spec "Scope and slice").
/// </summary>
public class HelmsDeepTests
{
    [Fact]
    public void TheScenarioRunsOnTheShireCalendarOnTheWestfoldMapFrom2MarchTo7March3019()
    {
        var scenario = ScenarioFile.Load(HelmsDeep.ScenarioPath);
        var sharedMap = MapFile.Load(RepoPaths.Fixture("helms-deep", "maps", "westfold.json"));

        Assert.Equal("Shire Reckoning", scenario.Calendar.Name);
        Assert.Equal(sharedMap.Places, scenario.Map.Places);
        Assert.Equal("2 March 3019", scenario.Calendar.Format(scenario.Start));
        var deadline = Assert.Single(scenario.EndConditions.OfType<DateEndCondition>());
        Assert.Equal("7 March 3019", scenario.Calendar.Format(deadline.Date));
    }

    [Fact]
    public void EveryRunEndsOnOneOfTheScenariosEndConditionsOrTheEndingRule()
    {
        var scenario = ScenarioFile.Load(HelmsDeep.ScenarioPath);

        for (ulong seed = 1; seed <= 200; seed++)
        {
            var run = Run.Complete(scenario, seed);

            Assert.True(run.IsOver);
            Assert.Contains(run.EndedBy, scenario.EndConditions.Select(c => c.Id).Concat(scenario.EndingRule.Endings));
        }
    }
}
