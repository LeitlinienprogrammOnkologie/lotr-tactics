using LotrTactics.Cli;
using LotrTactics.Tests.Scenarios;
using LotrTactics.Tests.Sway;
using static LotrTactics.Tests.Factions.SuccessionScenario;

namespace LotrTactics.Tests.Cli;

/// <summary>
/// <c>batch</c> prints, after the existing tallies, a sides tally: for each faction, in faction order, how many runs it
/// ended on each of the scenario's sides, in a column headed by the side's name, and neutral, how many runs saw it change
/// side, with the first seed, and how many saw its leader succeeded (spec "Batch report and CLI"; milestone 4's
/// "Reports and snapshot"). A scenario where no faction has a leader or moves prints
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
            TestScenario.On("24 September 3018", "regicide", Kill("king")),
            TestScenario.On("25 September 3018", "rousing", SwayScenario.Shift(Woods, +24)));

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

            Faction   good         evil         Neutral    Changed side   First seed   Leader succeeded   Name
            realm     3 (100.0%)   0 (0.0%)     0 (0.0%)   0 (0.0%)                    3 (100.0%)         The realm
            horde     0 (0.0%)     3 (100.0%)   0 (0.0%)   0 (0.0%)                    0 (0.0%)           The horde
            woods     3 (100.0%)   0 (0.0%)     0 (0.0%)   3 (100.0%)     7            0 (0.0%)           The woods

            """.ReplaceLineEndings("\n"),
            output);
    }

    [Fact]
    public void TheSidesTallyHasAColumnForEachDeclaredSideHeadedByItsNameThenNeutral()
    {
        // The sun and the moon are allied, and the storm hostile to both. Every run, the Woodfolk move 70 toward the
        // Moon on the first day, joining it, and so 70 away from the Storm.
        string json = TestScenario.WithAnchors(
            ThreeSideScenario.Json(),
            SwayScenario.Anchor("stirring", ThreeSideScenario.ShiftToward(SwayScenario.Woodfolk, "moon", 70)));
        File.WriteAllText(Path.Combine(_directory.FullName, "map.json"), TestScenario.TravelMap);
        string path = Path.Combine(_directory.FullName, "three-sides.json");
        File.WriteAllText(path, json);

        var (exit, output, error) = Invoke("batch", path, "--runs", "2");

        Assert.Equal((Program.Success, ""), (exit, error));
        Assert.Equal(
            """
            Sway test: 2 runs, seeds 1 to 2

            Anchor     Rolled       Fired        Name
            stirring   2 (100.0%)   2 (100.0%)   the stirring

            Ending     Runs         First seed
            deadline   2 (100.0%)   1

            Faction    the Sun      the Moon     the Storm    Neutral    Changed side   First seed   Leader succeeded   Name
            west       2 (100.0%)   0 (0.0%)     0 (0.0%)     0 (0.0%)   0 (0.0%)                    0 (0.0%)           The West
            east       0 (0.0%)     0 (0.0%)     2 (100.0%)   0 (0.0%)   0 (0.0%)                    0 (0.0%)           The East
            woodfolk   0 (0.0%)     2 (100.0%)   0 (0.0%)     0 (0.0%)   2 (100.0%)     1            0 (0.0%)           The Woodfolk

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
        string json = Json(realmsLine);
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
