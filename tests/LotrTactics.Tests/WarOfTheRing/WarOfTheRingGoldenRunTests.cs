using LotrTactics.Cli;
using LotrTactics.Core.Runs;
using LotrTactics.Tests.GoldenRuns;

namespace LotrTactics.Tests.WarOfTheRing;

/// <summary>
/// The War of the Ring's golden run (milestone 5's spec, "Testing Decisions"; ticket 29),
/// tests/LotrTactics.Tests/GoldenRuns/war-of-the-ring.seed-1.txt: the chronicle, the verdict, how each army stood and where
/// each faction ended, as the command line prints them for seed 1, played on to the war's ending. golden-runs.json lists it,
/// so the browser's golden-run check plays it too. When a change to the engine or the war alters it on purpose, regenerate
/// the file with <c>lotr-tactics run data/scenarios/war-of-the-ring/scenario.json --seed 1</c> redirected into it, and review
/// the difference.
/// </summary>
public class WarOfTheRingGoldenRunTests
{
    private static GoldenRun Golden { get; } = GoldenRun.Named("war-of-the-ring.seed-1.txt");

    [Fact]
    public void TheGoldenRunPinsTheChronicleTheVerdictHowTheArmiesStoodAndWhereEachFactionEnded()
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
        var run = Run.Complete(WarOfTheRing.Scenario, Golden.Seed);

        Assert.Equal(Golden.Chronicle, run.Chronicle.ToText());
        Assert.Equal(Path.GetFullPath(WarOfTheRing.ScenarioPath), Path.GetFullPath(Golden.ScenarioPath));
    }
}
