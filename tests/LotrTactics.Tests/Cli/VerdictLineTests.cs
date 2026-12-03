using LotrTactics.Cli;
using LotrTactics.Tests.Runs;
using LotrTactics.Tests.Scenarios;
using static LotrTactics.Tests.Verdicts.VerdictScenario;

namespace LotrTactics.Tests.Cli;

/// <summary>
/// After the chronicle, <c>run</c> prints a run's verdict (spec "Verdicts"): the side, what decided the war and when, or
/// that nothing did, for a scenario with verdict conditions alone. The scenarios are <see cref="EffectScenario"/>s, which
/// have no closing lines of their own.
/// </summary>
public sealed class VerdictLineTests : IDisposable
{
    private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory("lotr-tactics-cli-test-");

    public void Dispose() => _directory.Delete(recursive: true);

    [Theory]
    [InlineData("25 September 3018", "the dark side, by decided on 25 September 3018")]
    [InlineData("1 January 3019", "none")]
    public void RunPrintsTheVerdictAfterTheChronicleAndPlaysToTheEnding(string from, string verdict)
    {
        string json = WithVerdicts(EffectScenario.Json(), Verdict("decided", "evil", From(from)));
        json = TestScenario.Replace(json, "\"id\": \"evil\", \"name\": \"evil\"", "\"id\": \"evil\", \"name\": \"the dark\"");

        var (exit, output, error) = Run(json);

        Assert.Equal((Program.Success, ""), (exit, error));
        Assert.EndsWith($"30 October 3018: the deadline passes.\n\nVerdict: {verdict}.\n", output, StringComparison.Ordinal);
    }

    [Fact]
    public void AFactionsViewHasTheVerdictTooSinceEveryFactionKnowsIt()
    {
        var (_, output, _) = Run(WithVerdicts(EffectScenario.Json(), Verdict("decided", "evil", From("25 September 3018"))), "--faction", "travellers");

        Assert.Contains("\n25 September 3018: decided decides the war.\n", output, StringComparison.Ordinal);
        Assert.EndsWith("\n\nVerdict: evil side, by decided on 25 September 3018.\n", output, StringComparison.Ordinal);
    }

    [Fact]
    public void AScenarioWithoutVerdictsGetsNoLine()
    {
        var (_, output, _) = Run(EffectScenario.Json());

        Assert.EndsWith("30 October 3018: the deadline passes.\n", output, StringComparison.Ordinal);
    }

    [Fact]
    public void TheUsageDescribesTheVerdict()
    {
        using var output = new StringWriter();
        Program.Run(["help"], output, TextWriter.Null);

        Assert.Contains("With verdict conditions, the line after the chronicle is the run's verdict:", output.ToString(), StringComparison.Ordinal);
    }

    private (int Exit, string Output, string Error) Run(string json, params string[] options)
    {
        File.WriteAllText(Path.Combine(_directory.FullName, "map.json"), TestScenario.TravelMap);
        string path = Path.Combine(_directory.FullName, "scenario.json");
        File.WriteAllText(path, json);
        using var output = new StringWriter();
        using var error = new StringWriter();
        int exit = Program.Run(["run", path, .. options], output, error);
        return (exit, output.ToString(), error.ToString());
    }
}
