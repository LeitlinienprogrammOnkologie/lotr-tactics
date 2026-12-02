using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using LotrTactics.Cli;
using LotrTactics.Core.Maps;
using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Build;

namespace LotrTactics.Tests.GoldenRuns;

/// <summary>
/// The milestone-1 scenario, tests/LotrTactics.Tests/Fixtures/road-to-rivendell/scenarios/road-to-rivendell.json, and its golden run (design §15).
/// When a change to the engine or the scenario changes the chronicle on purpose, regenerate the golden file
/// with <c>lotr-tactics run tests/LotrTactics.Tests/Fixtures/road-to-rivendell/scenarios/road-to-rivendell.json --seed 1</c> (the run's
/// <see cref="GoldenRun.CliArguments"/>, from golden-runs.json) and review the difference.
/// </summary>
public class RoadToRivendellTests
{
    public static string ScenarioPath { get; } = RepoPaths.Fixture("road-to-rivendell", "scenarios", "road-to-rivendell.json");

    private static GoldenRun Golden { get; } = GoldenRun.Named("road-to-rivendell.seed-1.txt");

    /// <summary>The golden chronicle, with line endings as the core writes them whatever git did on checkout.</summary>
    public static string GoldenChronicle => Golden.Output;

    [Fact]
    public void TheScenarioRunsOnTheShireCalendarFrom23SeptemberTo30October3018()
    {
        var scenario = ScenarioFile.Load(ScenarioPath);

        Assert.Equal("Shire Reckoning", scenario.Calendar.Name);
        Assert.Equal("23 September 3018", scenario.Calendar.Format(scenario.Start));
        var deadline = Assert.Single(scenario.EndConditions.OfType<DateEndCondition>());
        Assert.Equal("30 October 3018", scenario.Calendar.Format(deadline.Date));
    }

    [Fact]
    public void TheFourHobbitsSetOutFromHobbitonOnTheSharedMapAndEveryRunEndsOnOneOfTheScenariosEndings()
    {
        var scenario = ScenarioFile.Load(ScenarioPath);
        var sharedMap = MapFile.Load(RepoPaths.Fixture("road-to-rivendell", "maps", "road-to-rivendell.json"));

        Assert.Equal(sharedMap.Places, scenario.Map.Places);
        var hobbits = scenario.Companies[0];
        Assert.Equal(["frodo", "sam", "merry", "pippin"], hobbits.Members);
        Assert.Equal(new AtPlace("hobbiton"), hobbits.Position);

        for (ulong seed = 1; seed <= 50; seed++)
        {
            var run = Run.Complete(scenario, seed);

            Assert.Contains(run.EndedBy, scenario.EndConditions.Select(c => c.Id).Concat(scenario.EndingRule.Endings));
        }
    }

    [Fact]
    public void ARunFromTheCliChroniclesTheRoadFrom23SeptemberToTheClosingEntryOfItsEnding()
    {
        var scenario = ScenarioFile.Load(ScenarioPath);

        for (ulong seed = 1; seed <= 10; seed++)
        {
            using var output = new StringWriter();
            using var error = new StringWriter();
            int exit = Program.Run(["run", ScenarioPath, "--seed", seed.ToString(CultureInfo.InvariantCulture)], output, error);
            var run = Run.Complete(scenario, seed);

            Assert.Equal((Program.Success, ""), (exit, error.ToString()));
            Assert.Equal(run.Chronicle.ToText(), output.ToString());
            var lines = output.ToString().TrimEnd('\n').Split('\n');
            Assert.StartsWith("23 September 3018: ", lines[0], StringComparison.Ordinal);
            Assert.All(lines, line => Assert.Matches(@"^\d{1,2} [A-Z][a-z]+ 3018: [A-Z].*\.$", line));
            var ending = Assert.Single(scenario.EndConditions, c => c.Id == run.EndedBy);
            Assert.Matches("^" + Regex.Replace(Regex.Escape(ending.Template.Text), @"\\\{[a-z]+}", ".+") + "$", lines[^1]);
        }
    }

    [Fact]
    public void TheGoldenRunPinsTheChronicle()
    {
        var run = Run.Complete(ScenarioFile.Load(Golden.ScenarioPath), Golden.Seed);

        Assert.Equal(GoldenChronicle, run.Chronicle.ToText());
    }

    [Fact]
    public void TwoRunsWithTheSameScenarioAndSeedGiveByteIdenticalChronicles()
    {
        byte[] first = Encoding.UTF8.GetBytes(Run.Complete(ScenarioFile.Load(Golden.ScenarioPath), Golden.Seed).Chronicle.ToText());
        byte[] second = Encoding.UTF8.GetBytes(Run.Complete(ScenarioFile.Load(Golden.ScenarioPath), Golden.Seed).Chronicle.ToText());

        Assert.Equal(first, second);
    }
}
