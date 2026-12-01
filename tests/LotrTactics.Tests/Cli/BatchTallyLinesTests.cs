using LotrTactics.Cli;
using LotrTactics.Tests.Scenarios;
using static LotrTactics.Tests.Armies.ArmyScenario;

namespace LotrTactics.Tests.Cli;

/// <summary>
/// <c>batch</c> over a scenario with armies prints, after the endings, how many runs saw each place change owner and
/// each army broken (spec "Batch report and CLI"). A scenario without armies prints its report as milestone 1 did.
/// </summary>
public sealed class BatchTallyLinesTests : IDisposable
{
    private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory("lotr-tactics-cli-test-");

    public void Dispose() => _directory.Delete(recursive: true);

    [Fact]
    public void BatchPrintsThePlacesCapturedAndTheArmiesBrokenAfterTheEndings()
    {
        // Every run, the raiders take Brookend on the first day, and the guard destroy them on the second and take it back.
        string path = Write(Json(
            armies:
            [
                Army("guard", "west", "ashford", strength: 1000, goes: "brookend"),
                Army("raiders", "east", "brookend", strength: 300),
                Army("herders", "hillfolk", "coldwell"),
            ],
            battles: BattleSection(casualtyRate: 0.5, noise: 0)));

        var (exit, output, error) = Invoke("batch", path, "--runs", "4", "--first-seed", "7");

        Assert.Equal((Program.Success, ""), (exit, error));
        Assert.Equal(
            """
            Army test: 4 runs, seeds 7 to 10

            Anchor   Rolled   Fired   Name

            Ending     Runs         First seed
            deadline   4 (100.0%)   7

            Place      Captured     First seed   Name
            ashford    0 (0.0%)                  Ashford
            brookend   4 (100.0%)   7            Brookend
            coldwell   0 (0.0%)                  Coldwell
            dunmere    0 (0.0%)                  Dunmere

            Army      Broken       Removed    First seed   Name
            guard     0 (0.0%)     0 (0.0%)                The guard
            raiders   4 (100.0%)   0 (0.0%)   7            The raiders
            herders   0 (0.0%)     0 (0.0%)                The herders

            """.ReplaceLineEndings("\n"),
            output);
    }

    [Fact]
    public void ABatchOfAScenarioWithoutArmiesPrintsOnlyTheAnchorsAndTheEndings()
    {
        var (_, output, _) = Invoke("batch", Write(Json()), "--runs", "2");

        Assert.Equal(
            """
            Army test: 2 runs, seeds 1 to 2

            Anchor   Rolled   Fired   Name

            Ending     Runs         First seed
            deadline   2 (100.0%)   1

            """.ReplaceLineEndings("\n"),
            output);
    }

    [Fact]
    public void TheUsageDescribesTheTallies()
    {
        var (_, output, _) = Invoke("help");

        Assert.Contains(
            "With armies, also print how many runs saw each place\n          change owner, and each army broken: retreat, rout or be destroyed in battle, or be\n          removed by an anchor, which is also counted apart.",
            output.ReplaceLineEndings("\n"),
            StringComparison.Ordinal);
    }

    private string Write(string json)
    {
        File.WriteAllText(Path.Combine(_directory.FullName, "map.json"), TestScenario.TravelMap);
        string path = Path.Combine(_directory.FullName, "scenario.json");
        File.WriteAllText(path, json);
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
