using LotrTactics.Cli;
using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.GoldenRuns;
using LotrTactics.Tests.InventedWorld;
using LotrTactics.Tests.Scenarios;

namespace LotrTactics.Tests.Cli;

/// <summary>
/// <c>batch --processes</c> shares the seeds out over several processes of the CLI (ADR-0004, amended December 2026; spec,
/// P3). The report is the same to the byte with any number of them, and one that fails fails the batch.
/// </summary>
public sealed class BatchProcessesTests : IDisposable
{
    private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory("lotr-tactics-cli-test-");

    public void Dispose() => _directory.Delete(recursive: true);

    [Theory]
    [InlineData("2")]
    [InlineData("3")]
    public void TheReportIsTheSameToTheByteWithAnyNumberOfProcesses(string processes)
    {
        // Between them, the scenarios fill every table of the report: incidents, armies, leaders, and sides that move.
        string[][] batches =
        [
            [EmberWar.ScenarioPath],
            [RohanAndTheEnts.ScenarioPath, "--place", "gandalf-heals-theoden:-50", "--place", "ents-march:-40@2", "--withdraw", "ents-march@4"],
        ];

        Assert.All(batches, batch =>
        {
            string[] args = ["batch", .. batch, "--runs", "23", "--first-seed", "8"];
            var alone = Invoke(args);

            Assert.Equal((Program.Success, ""), (alone.Exit, alone.Error));
            Assert.Equal(alone, Invoke([.. args, "--processes", "1"]));
            Assert.Equal(alone, Invoke([.. args, "--processes", processes]));
        });
    }

    [Fact]
    public void AProcessWithAPlacementTheScenarioCannotTakeFailsTheBatchWithItsErrorAndItsSeeds()
    {
        string[] args = ["batch", EmberWar.ScenarioPath, "--runs", "5", "--first-seed", "11", "--place", "no-such-anchor:+50"];
        var alone = Invoke(args);

        var (exit, output, error) = Invoke([.. args, "--processes", "2"]);

        Assert.Equal((Program.PlacementError, ""), (exit, output));
        Assert.Equal($"The process with seeds 11 to 13 failed, with exit code 3:{Environment.NewLine}{alone.Error}", error);
    }

    [Fact]
    public void AProcessWithARunThatThrowsFailsTheBatchWithItsErrorAndItsSeeds()
    {
        // Once the call fires, the walker looks for a way over routes so long that adding two up is more than a decimal holds.
        string path = Write(
            TestScenario.Replace(TestScenario.TravelMap, "\"travelDays\": ", "\"travelDays\": 5000000000000000000000000000"),
            """
            {
              "id": "call", "name": "The call", "probability": 0.5,
              "preconditions": [ { "kind": "dateWindow", "from": "23 September 3018" } ],
              "effects": [ { "kind": "rewriteGoals", "character": "walker", "goals": [ { "kind": "reachPlace", "place": "coldwell", "weight": 1 } ] } ],
              "template": "{date}: the call."
            }
            """);
        var scenario = ScenarioFile.Load(path);
        bool Throws(ulong seed) => Record.Exception(() => Run.Complete(scenario, seed)) is not null;
        ulong lastBefore = 1;
        while (Throws(lastBefore) || !Throws(lastBefore + 1))
        {
            lastBefore++;
        }

        var (exit, output, error) = Invoke("batch", path, "--runs", "2", "--first-seed", $"{lastBefore}", "--processes", "2");

        Assert.Equal((Program.BlockError, ""), (exit, output));
        Assert.StartsWith($"The process with seed {lastBefore + 1} failed, with exit code 4:{Environment.NewLine}System.OverflowException: ", error, StringComparison.Ordinal);
    }

    [Fact]
    public void AScenarioThatCannotBeLoadedFailsTheBatchAsWithOneProcess()
    {
        var alone = Invoke("batch", "no-such-scenario.json");

        Assert.Equal(Program.ScenarioError, alone.Exit);
        Assert.Equal(alone, Invoke("batch", "no-such-scenario.json", "--processes", "2"));
    }

    [Fact]
    public void TheUsageDescribesTheProcessesAndSaysTheDefaultIsOne()
    {
        string usage = Invoke("help").Output.ReplaceLineEndings("\n");

        Assert.Contains("      [--processes <n>] [--aftermath]\n", usage, StringComparison.Ordinal);
        Assert.Contains("--processes shares the seeds out over that many\n          processes, 1 by default", usage, StringComparison.Ordinal);
    }

    /// <summary>The option the processes are given is accepted from anyone, so the usage says it's theirs alone, and what it does.</summary>
    [Fact]
    public void TheUsageSaysTheOptionTheProcessesAreGivenIsNotForUseByHand()
    {
        string usage = string.Join(' ', Invoke("help").Output.Split((char[])[' ', '\r', '\n'], StringSplitOptions.RemoveEmptyEntries));

        Assert.Contains(
            "Each of them is a batch given --block-of <id> with this one's process id, so that it hands its runs " +
            "over to this one as lines of JSON in place of a report. That option is for them alone, not for use by hand.",
            usage,
            StringComparison.Ordinal);
    }

    /// <summary>Writes the travel test scenario, where nobody has a goal, with <paramref name="anchor"/>, beside <paramref name="map"/>, and returns its path.</summary>
    private string Write(string map, string anchor)
    {
        File.WriteAllText(Path.Combine(_directory.FullName, "map.json"), map);
        string path = Path.Combine(_directory.FullName, "scenario.json");
        File.WriteAllText(path, TestScenario.WithAnchors(TestScenario.TravelJson(walkerGoes: null), anchor));
        return path;
    }

    private static (int Exit, string Output, string Error) Invoke(params string[] args)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        int exit = Program.Run(args, output, error);
        return (exit, output.ToString(), error.ToString());
    }
}
