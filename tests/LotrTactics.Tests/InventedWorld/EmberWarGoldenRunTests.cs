using LotrTactics.Cli;
using LotrTactics.Core.Runs;
using LotrTactics.Tests.GoldenRuns;

namespace LotrTactics.Tests.InventedWorld;

/// <summary>
/// The invented world's golden run (spec "Invented test world"), tests/LotrTactics.Tests/GoldenRuns/the-ember-war.seed-1.txt:
/// the chronicle, the closing army lines and the closing faction lines the command line prints for seed 1. golden-runs.json
/// lists it, so the browser's golden-run check plays it too. When a change to the engine or the world alters it on
/// purpose, regenerate the file with
/// <c>lotr-tactics run tests/LotrTactics.Tests/Fixtures/the-ember-war/scenarios/the-ember-war.json --seed 1</c> redirected
/// into it, and review the difference.
/// </summary>
public class EmberWarGoldenRunTests
{
    private static GoldenRun Golden { get; } = GoldenRun.Named("the-ember-war.seed-1.txt");

    [Fact]
    public void TheGoldenRunPinsTheChronicleHowTheArmiesStoodAndWhereEachFactionEnded()
    {
        using var output = new StringWriter();
        using var error = new StringWriter();

        int exit = Program.Run(Golden.CliArguments, output, error);

        Assert.Equal((Program.Success, ""), (exit, error.ToString()));
        Assert.Equal(Golden.Output, output.ToString());
    }

    [Fact]
    public void ARunFromCodeGivesTheGoldenChronicle()
    {
        var run = Run.Complete(EmberWar.Scenario, Golden.Seed);

        Assert.Equal(Golden.Chronicle, run.Chronicle.ToText());
        Assert.Equal(EmberWar.ScenarioPath, Golden.ScenarioPath);
    }
}
