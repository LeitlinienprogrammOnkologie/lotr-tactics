using LotrTactics.Cli;
using LotrTactics.Core.Placements;
using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.GoldenRuns;
using LotrTactics.Tests.Scenarios;

namespace LotrTactics.Tests.Cli;

/// <summary>Fate acts through the run command's options (design §3): <c>--place</c> and <c>--withdraw</c>.</summary>
public class FateOptionTests
{
    private const string Strider = "strider-joins-at-bree";

    private static string ScenarioPath => RoadToRivendellTests.ScenarioPath;

    [Fact]
    public void TheUsageDescribesPlacementsAndWithdrawals()
    {
        string usage = Invoke().Output;

        Assert.Contains("[--place <anchor>:<shift>[@<tick>]]", usage, StringComparison.Ordinal);
        Assert.Contains("[--withdraw <anchor>@<tick>]", usage, StringComparison.Ordinal);
    }

    [Fact]
    public void APlacementShiftsItsAnchorAndTheRunEndsWithFatesAccount()
    {
        // Strider joins at seed 1 at his anchor's 85%. Lowered by 85 percentage points, he cannot.
        var (exit, output, error) = Invoke("run", ScenarioPath, "--place", $"{Strider}:-85");

        Assert.Equal((Program.Success, ""), (exit, error));
        string golden = RoadToRivendellTests.GoldenChronicle;
        string striderJoins = Assert.Single(golden.Split('\n'), l => l.Contains("A Ranger called Strider", StringComparison.Ordinal));
        var run = Run.Complete(ScenarioFile.Load(ScenarioPath), seed: 1, [new Placement(Strider, -85, Tick: 0)]);
        Assert.DoesNotContain(striderJoins, run.Chronicle.ToText(), StringComparison.Ordinal);
        Assert.Equal(
            run.Chronicle.ToText() +
            """

            Fate points: budget 12, spent 8.5, refunded 0, locked 0, unused 3.5.
            strider-joins-at-bree:-85@0 spent 8.5 on 29 September 3018 (tick 6), when the anchor rolled at 0% and missed.

            """.ReplaceLineEndings("\n"),
            output);
    }

    [Fact]
    public void TheAccountShowsLockedPlacementsAndOnesThatCameTooLate()
    {
        const string walkerAtColdwell = """{ "kind": "atPlace", "characters": ["walker"], "place": "coldwell" }""";
        const string walkerMeetsLoner = """{ "kind": "atPlace", "characters": ["walker", "loner"], "place": "dunmere" }""";
        string json = TestScenario.WithAnchors(
                TestScenario.TravelJson(walkerGoes: "dunmere", withLoner: true),
                $$"""{ "id": "detour", "name": "The detour", "probability": 0.5, "preconditions": [ {{walkerAtColdwell}} ], "template": "{date}: detour." }""",
                $$"""{ "id": "meeting", "name": "The meeting", "probability": 0.9, "preconditions": [ {{walkerMeetsLoner}} ], "template": "{date}: meeting." }""")
            .Replace("\"endConditions\": [", "\"fate\": { \"budget\": 10, \"costPer10Points\": 2 },\n  \"endConditions\": [", StringComparison.Ordinal);

        var (exit, output, _) = InvokeOn(json, "--place", "detour:+20", "--place", "meeting:-10@3", "--place", "meeting:+10@1");

        Assert.Equal(Program.Success, exit);
        Assert.Equal(
            """
            Fate points: budget 10, spent 2, refunded 0, locked 4, unused 4.
            detour:+20@0 locked 4: the anchor never rolled.
            meeting:+10@1 spent 2 on 25 September 3018 (tick 2), when the anchor rolled at 100% and fired.
            meeting:-10@3 came too late and cost nothing: the anchor rolled on 25 September 3018 (tick 2).

            """.ReplaceLineEndings("\n"),
            output.Split("\n\n")[1]);
    }

    [Fact]
    public void APlacementOverTheFateBudgetIsRejectedWithTheReason()
    {
        var (exit, output, error) = Invoke("run", ScenarioPath, "--place", $"{Strider}:+100", "--place", $"{Strider}:+30@1");

        Assert.Equal(Program.PlacementError, exit);
        Assert.Empty(output);
        Assert.Equal(
            $"The placement of +30 percentage points on '{Strider}' on tick 1 costs 3 fate points, but only 2 of the fate budget of 12 are free then.\n",
            error.ReplaceLineEndings("\n"));
    }

    [Fact]
    public void APlacementOnAnAnchorTheScenarioDoesNotHaveIsRejectedWithTheReason()
    {
        var (exit, output, error) = Invoke("run", ScenarioPath, "--place", "eagles-come:+50@2");

        Assert.Equal(Program.PlacementError, exit);
        Assert.Empty(output);
        Assert.Contains("'eagles-come' is not one of the scenario's anchors", error, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("--place")]
    [InlineData("--place", "strider-joins-at-bree")]
    [InlineData("--place", "strider-joins-at-bree:20")]
    [InlineData("--place", "strider-joins-at-bree:+")]
    [InlineData("--place", "strider-joins-at-bree:+twenty")]
    [InlineData("--place", ":+20")]
    [InlineData("--place", "strider-joins-at-bree:+20@")]
    [InlineData("--place", "strider-joins-at-bree:+20@-1")]
    [InlineData("--place", "strider-joins-at-bree:+20@soon")]
    [InlineData("--withdraw")]
    [InlineData("--withdraw", "strider-joins-at-bree")]
    [InlineData("--withdraw", "strider-joins-at-bree@later")]
    public void MalformedPlacementsAndWithdrawalsFailWithUsageOnStandardError(params string[] fate)
    {
        var (exit, output, error) = Invoke(["run", ScenarioPath, .. fate]);

        Assert.Equal(Program.UsageError, exit);
        Assert.Empty(output);
        Assert.Contains("Usage: lotr-tactics", error, StringComparison.Ordinal);
    }

    private static (int Exit, string Output, string Error) InvokeOn(string scenarioJson, params string[] fate)
    {
        var directory = Directory.CreateTempSubdirectory("lotr-tactics-cli-test-");
        try
        {
            string path = Path.Combine(directory.FullName, "scenario.json");
            File.WriteAllText(path, scenarioJson);
            File.WriteAllText(Path.Combine(directory.FullName, "map.json"), TestScenario.TravelMap);
            return Invoke(["run", path, .. fate]);
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    private static (int Exit, string Output, string Error) Invoke(params string[] args)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        int exit = Program.Run(args, output, error);
        return (exit, output.ToString(), error.ToString());
    }
}
