using LotrTactics.Cli;
using LotrTactics.Core.Batches;
using LotrTactics.Core.Runs;
using LotrTactics.Tests.GoldenRuns;
using LotrTactics.Tests.InventedWorld;
using LotrTactics.Tests.Runs;
using LotrTactics.Tests.Scenarios;
using static LotrTactics.Tests.Verdicts.VerdictScenario;

namespace LotrTactics.Tests.Cli;

/// <summary>
/// <c>batch</c> stops each run at its verdict unless <c>--aftermath</c> asks for the rest (design §10, §12; spec "Verdicts"),
/// and tells the two apart in its report. At seed 1 the Ember War is decided for the Crown four days before it ends.
/// </summary>
public sealed class BatchAftermathTests : IDisposable
{
    private static readonly string[] EmberWarBatch = ["batch", EmberWar.ScenarioPath, "--runs", "7"];

    private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory("lotr-tactics-cli-test-");

    public void Dispose() => _directory.Delete(recursive: true);

    [Fact]
    public void ABatchStopsAtTheVerdictsAndItsReportSaysSo()
    {
        var (exit, output, error) = Invoke(EmberWarBatch);

        Assert.Equal((Program.Success, ""), (exit, error));
        Assert.Equal(Batch.Complete(EmberWar.Scenario, new SeedRange(First: 1, Count: 7)).ToText(), output);
        Assert.Contains("\nstopped at its verdict   ", output, StringComparison.Ordinal);
        Assert.Contains("\nhorde-broken ", output, StringComparison.Ordinal);
    }

    [Fact]
    public void ABatchAskedForTheAftermathPlaysEveryRunToItsEndWithAnyNumberOfProcesses()
    {
        var (exit, output, error) = Invoke([.. EmberWarBatch, "--aftermath"]);

        Assert.Equal((Program.Success, ""), (exit, error));
        Assert.Equal(Batch.Complete(EmberWar.Scenario, new SeedRange(First: 1, Count: 7), seed => Run.Complete(EmberWar.Scenario, seed)).ToText(), output);
        Assert.DoesNotContain("stopped at its verdict", output, StringComparison.Ordinal);
        Assert.Contains("\nhorde-broken ", output, StringComparison.Ordinal);
        Assert.Equal(output, Invoke(["batch", "--aftermath", .. EmberWarBatch[1..], "--processes", "2"]).Output);
    }

    [Fact]
    public void FateActsInARunThatStopsAtItsVerdictAsInAnyOther()
    {
        // An omen certain to come decides the war on the first day, unless Fate stops it.
        string json = TestScenario.Replace(
            WithVerdicts(EffectScenario.Json(), Verdict("foretold", "evil", """{ "kind": "fired", "anchor": "omen" }""")),
            "\"endConditions\": [",
            "\"fate\": { \"budget\": 12, \"costPer10Points\": 1 },\n  \"endConditions\": [");
        File.WriteAllText(Path.Combine(_directory.FullName, "map.json"), TestScenario.TravelMap);
        string path = Path.Combine(_directory.FullName, "scenario.json");
        File.WriteAllText(path, TestScenario.WithAnchors(json, EffectScenario.Anchor("omen", "")));

        string foretold = Invoke("batch", path, "--runs", "4").Output;
        string prevented = Invoke("batch", path, "--runs", "4", "--place", "omen:-100").Output;

        Assert.Contains("\nstopped at its verdict   4 (100.0%)   1\n", foretold, StringComparison.Ordinal);
        Assert.Contains("\nforetold   4 (100.0%)   1            evil\n", foretold, StringComparison.Ordinal);
        Assert.Contains("\ndeadline   4 (100.0%)   1\n", prevented, StringComparison.Ordinal);
        Assert.Contains("\nnone       4 (100.0%)   1\n", prevented, StringComparison.Ordinal);
    }

    [Fact]
    public void AScenarioWithoutVerdictsIsReportedAsItWasWithTheAftermathOrWithout()
    {
        string[] batch = ["batch", RohanAndTheEnts.ScenarioPath, "--runs", "5"];

        var (exit, output, _) = Invoke([.. batch, "--aftermath"]);

        Assert.Equal(Program.Success, exit);
        Assert.Equal(Invoke(batch).Output, output);
        Assert.DoesNotContain("erdict", output, StringComparison.Ordinal);
    }

    [Fact]
    public void TheUsageDescribesTheVerdictsAndTheAftermath()
    {
        string usage = Invoke("help").Output.ReplaceLineEndings("\n");

        Assert.Contains("[--processes <n>] [--aftermath]\n", usage, StringComparison.Ordinal);
        Assert.Contains("With verdict conditions, also print how many runs were decided by each,", usage, StringComparison.Ordinal);
        Assert.Contains("unless --aftermath plays it out to its ending.", usage, StringComparison.Ordinal);
    }

    private static (int Exit, string Output, string Error) Invoke(params string[] args)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        int exit = Program.Run(args, output, error);
        return (exit, output.ToString(), error.ToString());
    }
}
