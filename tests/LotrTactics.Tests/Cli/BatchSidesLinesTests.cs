using LotrTactics.Cli;
using LotrTactics.Tests.Scenarios;
using LotrTactics.Tests.Sway;
using static LotrTactics.Tests.Factions.SuccessionScenario;

namespace LotrTactics.Tests.Cli;

/// <summary>
/// <c>batch</c> prints, after the existing tallies, a sides tally: for each faction, in faction order, how many runs it
/// ended on the good side, neutral and on the evil side, how many runs saw it change side, with the first seed, and how
/// many saw its leader succeeded (spec "Batch report and CLI"). A scenario where no faction has a leader or moves prints
/// its report as before. The scenarios are <see cref="SuccessionScenario"/>s with the templates for a change of side.
/// </summary>
public sealed class BatchSidesLinesTests : IDisposable
{
    private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory("lotr-tactics-cli-test-");

    public void Dispose() => _directory.Delete(recursive: true);

    [Fact]
    public void BatchPrintsTheSidesTallyAfterTheEndingsInFactionOrder()
    {
        // Every run, the woods are roused onto the good side, and the king is killed and succeeded by the heir.
        string path = Write(
            RealmsLine,
            On("24 September 3018", "regicide", Kill("king")),
            On("25 September 3018", "rousing", SwayScenario.Shift(Woods, +24)));

        var (exit, output, error) = Invoke("batch", path, "--runs", "3", "--first-seed", "7");

        Assert.Equal((Program.Success, ""), (exit, error));
        Assert.Equal(
            """
            Succession test: 3 runs, seeds 7 to 9

            Anchor     Rolled       Fired        Name
            regicide   3 (100.0%)   3 (100.0%)   the regicide
            rousing    3 (100.0%)   3 (100.0%)   the rousing

            Ending     Runs         First seed
            deadline   3 (100.0%)   7

            Faction   Good         Neutral    Evil         Changed side   First seed   Leader succeeded   Name
            realm     3 (100.0%)   0 (0.0%)   0 (0.0%)     0 (0.0%)                    3 (100.0%)         The realm
            horde     0 (0.0%)     0 (0.0%)   3 (100.0%)   0 (0.0%)                    0 (0.0%)           The horde
            woods     3 (100.0%)   0 (0.0%)   0 (0.0%)     3 (100.0%)     7            0 (0.0%)           The woods

            """.ReplaceLineEndings("\n"),
            output);
    }

    [Fact]
    public void ABatchOfAScenarioWhereNoFactionHasALeaderOrMovesPrintsNothingNew()
    {
        File.WriteAllText(Path.Combine(_directory.FullName, "map.json"), TestScenario.TravelMap);
        string path = Path.Combine(_directory.FullName, "sway.json");
        File.WriteAllText(path, SwayScenario.Json());

        var (_, output, _) = Invoke("batch", path, "--runs", "2");

        Assert.Equal(
            """
            Sway test: 2 runs, seeds 1 to 2

            Anchor   Rolled   Fired   Name

            Ending     Runs         First seed
            deadline   2 (100.0%)   1

            """.ReplaceLineEndings("\n"),
            output);
    }

    [Fact]
    public void TheUsageDescribesTheSidesTally()
    {
        var (_, output, _) = Invoke("help");

        Assert.Contains(
            "With faction leaders, or\n          dispositions that move, also print how many runs ended with each faction on each\n          side, saw it change side and saw its leader succeeded.",
            output.ReplaceLineEndings("\n"),
            StringComparison.Ordinal);
    }

    /// <summary>
    /// Writes the scenario, with the realm's leader and line as <paramref name="realmsLine"/> gives them, the templates
    /// for a change of side, and <paramref name="anchors"/>, beside the travel map, and returns its path.
    /// </summary>
    private string Write(string realmsLine = RealmsLine, params string[] anchors)
    {
        string json = Json(realmsLine).Replace("\"templates\": {", "\"templates\": {\n    " + SwayScenario.SideTemplates, StringComparison.Ordinal);
        File.WriteAllText(Path.Combine(_directory.FullName, "map.json"), TestScenario.TravelMap);
        string path = Path.Combine(_directory.FullName, "scenario.json");
        File.WriteAllText(path, anchors.Length == 0 ? json : TestScenario.WithAnchors(json, anchors));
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
