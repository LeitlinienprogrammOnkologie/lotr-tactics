using LotrTactics.Cli;
using LotrTactics.Tests.GoldenRuns;

namespace LotrTactics.Tests.Cli;

public class RunCommandTests
{
    private static string ScenarioPath => RoadToRivendellTests.ScenarioPath;

    [Fact]
    public void RunPrintsTheChronicleOfTheScenarioForTheSeed()
    {
        var (exit, output, error) = Invoke("run", ScenarioPath, "--seed", "1");

        Assert.Equal(Program.Success, exit);
        Assert.Equal(RoadToRivendellTests.GoldenChronicle, output);
        Assert.Empty(error);
    }

    [Fact]
    public void TheSeedDefaultsToOne()
    {
        Assert.Equal(Invoke("run", ScenarioPath, "--seed", "1"), Invoke("run", ScenarioPath));
    }

    [Fact]
    public void TheUsageDescribesTheRunCommand()
    {
        Assert.Contains("run <scenario.json> [--seed <n>]", Invoke().Output, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("run")]
    [InlineData("run", "{scenario}", "--seed")]
    [InlineData("run", "{scenario}", "--seed", "minus-one")]
    [InlineData("run", "{scenario}", "--seed", "-1")]
    [InlineData("run", "{scenario}", "--colour", "red")]
    [InlineData("run", "{scenario}", "{scenario}")]
    public void MalformedArgumentsFailWithUsageOnStandardError(params string[] args)
    {
        var (exit, output, error) = Invoke(args.Select(a => a == "{scenario}" ? ScenarioPath : a).ToArray());

        Assert.Equal(Program.UsageError, exit);
        Assert.Empty(output);
        Assert.Contains("Usage: lotr-tactics", error, StringComparison.Ordinal);
    }

    [Fact]
    public void AScenarioThatCannotBeLoadedFailsWithTheReason()
    {
        var (exit, output, error) = Invoke("run", "no-such-scenario.json");

        Assert.Equal(Program.ScenarioError, exit);
        Assert.Empty(output);
        Assert.Contains("no-such-scenario.json", error, StringComparison.Ordinal);
    }

    private static (int Exit, string Output, string Error) Invoke(params string[] args)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        int exit = Program.Run(args, output, error);
        return (exit, output.ToString(), error.ToString());
    }
}
