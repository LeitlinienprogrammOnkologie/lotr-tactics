using LotrTactics.Cli;
using LotrTactics.Tests.Incidents;
using LotrTactics.Tests.Scenarios;

namespace LotrTactics.Tests.Cli;

/// <summary>
/// <c>batch</c> over a scenario with incidents prints, last, how many runs saw each incident happen and the first seed that
/// did (spec, "Run, snapshot, batch and CLI"). The scenario is an <see cref="IncidentScenario"/>: the walkers wait at
/// Ashford, where every day brings an incident, and nobody comes to Brookend.
/// </summary>
public sealed class BatchIncidentLinesTests : IDisposable
{
    private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory("lotr-tactics-cli-test-");

    public void Dispose() => _directory.Delete(recursive: true);

    [Fact]
    public void BatchPrintsHowManyRunsSawEachIncidentAfterTheEndings()
    {
        File.WriteAllText(Path.Combine(_directory.FullName, "map.json"), TestScenario.TravelMap);
        File.WriteAllText(
            Path.Combine(_directory.FullName, "incidents.json"),
            IncidentScenario.FileWithCommon(IncidentScenario.With(IncidentScenario.Incident("rain"), "\"where\": \"place\""), ("brookend", IncidentScenario.Incident("fog"))));
        string path = Path.Combine(_directory.FullName, "scenario.json");
        File.WriteAllText(path, IncidentScenario.Json());

        using var output = new StringWriter();
        using var error = new StringWriter();
        int exit = Program.Run(["batch", path, "--runs", "3", "--first-seed", "5"], output, error);

        Assert.Equal((Program.Success, ""), (exit, error.ToString()));
        Assert.Equal(
            """
            Encounter test: 3 runs, seeds 5 to 7

            Anchor   Rolled   Fired   Name

            Ending     Runs         First seed
            deadline   3 (100.0%)   5

            Incident   Runs         First seed   Name
            fog        0 (0.0%)                  the fog
            rain       3 (100.0%)   5            the rain

            """.ReplaceLineEndings("\n"),
            output.ToString());
    }

    [Fact]
    public void TheUsageSaysBatchPrintsTheIncidents()
    {
        using var output = new StringWriter();

        Program.Run(["help"], output, TextWriter.Null);

        Assert.Contains(
            "With incidents, also print how many\n          runs saw each incident happen.",
            output.ToString().ReplaceLineEndings("\n"),
            StringComparison.Ordinal);
    }
}
