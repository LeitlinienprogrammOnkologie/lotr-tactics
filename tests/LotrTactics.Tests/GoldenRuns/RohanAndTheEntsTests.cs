using LotrTactics.Core.Maps;
using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Build;

namespace LotrTactics.Tests.GoldenRuns;

/// <summary>
/// The milestone-3 scenario, tests/LotrTactics.Tests/Fixtures/rohan-and-the-ents/scenarios/rohan-and-the-ents.json: the week from 30 February 3019, when the Entmoot
/// begins at Derndingle while Théoden sits under Gríma's counsel at Edoras, to 7 March 3019 (spec "Scope and slice").
/// </summary>
public class RohanAndTheEntsTests
{
    [Fact]
    public void TheScenarioRunsOnTheShireCalendarOnTheFangornAndWestfoldMapFrom30FebruaryTo7March3019()
    {
        var scenario = ScenarioFile.Load(RohanAndTheEnts.ScenarioPath);
        var sharedMap = MapFile.Load(RepoPaths.Fixture("rohan-and-the-ents", "maps", "fangorn-and-the-westfold.json"));

        Assert.Equal("Shire Reckoning", scenario.Calendar.Name);
        Assert.Equal(sharedMap.Places, scenario.Map.Places);
        Assert.Equal("30 February 3019", scenario.Calendar.Format(scenario.Start));
        Assert.Equal("1 March 3019", RohanAndTheEnts.DateOf(1));
        var deadline = Assert.Single(scenario.EndConditions.OfType<DateEndCondition>());
        Assert.Equal("7 March 3019", scenario.Calendar.Format(deadline.Date));
    }

    [Fact]
    public void EveryRunEndsOnOneOfTheScenariosEndConditionsOrTheEndingRule()
    {
        var scenario = ScenarioFile.Load(RohanAndTheEnts.ScenarioPath);

        for (ulong seed = 1; seed <= 200; seed++)
        {
            var run = Run.Complete(scenario, seed);

            Assert.True(run.IsOver);
            Assert.Contains(run.EndedBy, scenario.EndConditions.Select(c => c.Id).Concat(scenario.EndingRule.Endings));
        }
    }
}
