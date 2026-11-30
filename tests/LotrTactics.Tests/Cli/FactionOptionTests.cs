using LotrTactics.Cli;
using LotrTactics.Tests.Knowledge;
using LotrTactics.Tests.Scenarios;

namespace LotrTactics.Tests.Cli;

/// <summary><c>run</c> prints the true chronicle by default, and with <c>--faction</c> that faction's view of it.</summary>
public sealed class FactionOptionTests : IDisposable
{
    private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory("lotr-tactics-cli-test-");

    /// <summary>The watch waits at Dunmere, so the watchers never learn of the walkers' journey to Brookend.</summary>
    private string ScenarioPath
    {
        get
        {
            File.WriteAllText(Path.Combine(_directory.FullName, "map.json"), TestScenario.TravelMap);
            string path = Path.Combine(_directory.FullName, "scenario.json");
            File.WriteAllText(path, WatchScenario.Json(walkersGo: "brookend", watchAt: "dunmere"));
            return path;
        }
    }

    public void Dispose() => _directory.Delete(recursive: true);

    [Fact]
    public void TheFactionOptionPrintsOnlyTheEntriesThatFactionKnowsAbout()
    {
        string path = ScenarioPath;

        var truth = Invoke("run", path);
        var (exit, output, error) = Invoke("run", path, "--faction", WatchScenario.Watchers);

        Assert.Equal(Program.Success, exit);
        Assert.Empty(error);
        Assert.Equal("23 September 3018: the run starts.\n30 October 3018: the deadline passes.\n", output);
        Assert.Contains("The walkers arrive at Brookend.", truth.Output, StringComparison.Ordinal);
        Assert.Equal(truth.Output, Invoke("run", path, "--faction", WatchScenario.Travellers).Output);
    }

    [Fact]
    public void AFactionTheScenarioLacksFailsAndNamesTheFactionsItHas()
    {
        var (exit, output, error) = Invoke("run", ScenarioPath, "--faction", "riders");

        Assert.Equal(Program.UsageError, exit);
        Assert.Empty(output);
        Assert.Contains("'riders'", error, StringComparison.Ordinal);
        Assert.Contains("travellers, watchers", error, StringComparison.Ordinal);
    }

    [Fact]
    public void TheFactionOptionNeedsAFaction()
    {
        var (exit, output, error) = Invoke("run", ScenarioPath, "--faction");

        Assert.Equal(Program.UsageError, exit);
        Assert.Empty(output);
        Assert.Contains("--faction", error, StringComparison.Ordinal);
    }

    [Fact]
    public void TheUsageDescribesTheFactionOption()
    {
        Assert.Contains("run <scenario.json> [--seed <n>] [--faction <id>]", Invoke().Output, StringComparison.Ordinal);
    }

    private static (int Exit, string Output, string Error) Invoke(params string[] args)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        int exit = Program.Run(args, output, error);
        return (exit, output.ToString(), error.ToString());
    }
}
