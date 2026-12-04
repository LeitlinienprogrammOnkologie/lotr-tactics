using LotrTactics.Cli;
using LotrTactics.Core.Runs;
using LotrTactics.Tests.GoldenRuns;
using LotrTactics.Tests.Scenarios;

namespace LotrTactics.Tests.InventedWorld;

/// <summary>
/// The invented world's golden run (spec "Invented test world"), tests/LotrTactics.Tests/GoldenRuns/the-ember-war.seed-1.txt:
/// the chronicle, the verdict, the closing army lines and the closing faction lines the command line prints for seed 1. golden-runs.json
/// lists it, so the browser's golden-run check plays it too. When a change to the engine or the world alters it on
/// purpose, regenerate the file with
/// <c>lotr-tactics run tests/LotrTactics.Tests/Fixtures/the-ember-war/scenarios/the-ember-war.json --seed 1</c> redirected
/// into it, and review the difference.
/// </summary>
public class EmberWarGoldenRunTests
{
    private static GoldenRun Golden { get; } = GoldenRun.Named("the-ember-war.seed-1.txt");

    [Fact]
    public void TheGoldenRunPinsTheChronicleTheVerdictHowTheArmiesStoodAndWhereEachFactionEnded()
    {
        using var output = new StringWriter();
        using var error = new StringWriter();

        int exit = Program.Run(Golden.CliArguments, output, error);

        Assert.Equal((Program.Success, ""), (exit, error.ToString()));
        Assert.Equal(Golden.Output, output.ToString());
    }

    /// <summary>
    /// The world as a folder, its lists split over several files each (spec "Scenarios in folders"). The scenario file is
    /// its source, so the world has no second copy to keep in step.
    /// </summary>
    [Fact]
    public void TheWorldInAFolderPlaysTheGoldenRunToTheByte()
    {
        var directory = Directory.CreateTempSubdirectory("lotr-tactics-test-");
        try
        {
            ScenarioFolder.Split(EmberWar.ScenarioPath).WriteTo(directory.FullName);
            using var output = new StringWriter();
            using var error = new StringWriter();

            int exit = Program.Run(["run", Path.Combine(directory.FullName, "scenario.json"), .. Golden.CliArguments[2..]], output, error);

            Assert.Equal((Program.Success, ""), (exit, error.ToString()));
            Assert.Equal(Golden.Output, output.ToString());
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    [Fact]
    public void ARunFromCodeGivesTheGoldenChronicle()
    {
        var run = Run.Complete(EmberWar.Scenario, Golden.Seed);

        Assert.Equal(Golden.Chronicle, run.Chronicle.ToText());
        Assert.Equal(EmberWar.ScenarioPath, Golden.ScenarioPath);
    }
}
