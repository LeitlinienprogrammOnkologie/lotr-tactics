using System.Text;
using LotrTactics.Core.Maps;
using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Build;

namespace LotrTactics.Tests.GoldenRuns;

/// <summary>
/// The milestone-1 scenario, data/scenarios/road-to-rivendell.json, and its golden run (design §15).
/// When a change to the engine or the scenario changes the chronicle on purpose, regenerate the golden file
/// with <c>lotr-tactics run data/scenarios/road-to-rivendell.json --seed 1</c> and review the difference.
/// </summary>
public class RoadToRivendellTests
{
    public const ulong GoldenSeed = 1;

    public static string ScenarioPath { get; } = RepoPaths.At("data", "scenarios", "road-to-rivendell.json");

    public static string GoldenPath { get; } = RepoPaths.At("tests", "LotrTactics.Tests", "GoldenRuns", "road-to-rivendell.seed-1.txt");

    /// <summary>The golden chronicle, with line endings as the engine writes them whatever git did on checkout.</summary>
    public static string GoldenChronicle => File.ReadAllText(GoldenPath).ReplaceLineEndings("\n");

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
    public void TheFourHobbitsSetOutFromHobbitonOnTheSharedMapAndTheRunEndsWhenFrodoReachesBree()
    {
        var scenario = ScenarioFile.Load(ScenarioPath);
        var sharedMap = MapFile.Load(RepoPaths.At("data", "maps", "road-to-rivendell.json"));

        Assert.Equal(sharedMap.Places, scenario.Map.Places);
        var hobbits = Assert.Single(scenario.Companies);
        Assert.Equal(["frodo", "sam", "merry", "pippin"], hobbits.Members);
        Assert.Equal(new AtPlace("hobbiton"), hobbits.Position);
        var reachesBree = Assert.Single(scenario.EndConditions.OfType<ReachesEndCondition>());
        Assert.Equal(("frodo", "bree"), (reachesBree.Character, reachesBree.Place));

        var run = Run.Complete(scenario, GoldenSeed);

        Assert.Equal(reachesBree.Id, run.EndedBy);
    }

    [Fact]
    public void TheGoldenRunPinsTheChronicle()
    {
        var run = Run.Complete(ScenarioFile.Load(ScenarioPath), GoldenSeed);

        Assert.Equal(GoldenChronicle, run.Chronicle.ToText());
    }

    [Fact]
    public void TwoRunsWithTheSameScenarioAndSeedGiveByteIdenticalChronicles()
    {
        byte[] first = Encoding.UTF8.GetBytes(Run.Complete(ScenarioFile.Load(ScenarioPath), GoldenSeed).Chronicle.ToText());
        byte[] second = Encoding.UTF8.GetBytes(Run.Complete(ScenarioFile.Load(ScenarioPath), GoldenSeed).Chronicle.ToText());

        Assert.Equal(first, second);
    }
}
