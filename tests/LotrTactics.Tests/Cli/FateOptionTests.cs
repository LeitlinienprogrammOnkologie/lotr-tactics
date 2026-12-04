using LotrTactics.Cli;
using LotrTactics.Core.Placements;
using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.GoldenRuns;
using LotrTactics.Tests.InventedWorld;
using LotrTactics.Tests.Scenarios;

namespace LotrTactics.Tests.Cli;

/// <summary>Fate acts through the run command's options (design §3): <c>--place</c> and <c>--withdraw</c>.</summary>
public class FateOptionTests
{
    private const string Strider = "strider-joins-at-bree";

    private const string Smoke = "the-smoke-at-scorchgate";

    private static string ScenarioPath => RoadToRivendellTests.ScenarioPath;

    [Fact]
    public void TheUsageDescribesPlacementsAndWithdrawals()
    {
        string usage = Invoke().Output;

        Assert.Contains("[--place <anchor>:<shift>[@<tick>]]", usage, StringComparison.Ordinal);
        Assert.Contains("[--withdraw <anchor>@<tick>]", usage, StringComparison.Ordinal);
    }

    [Fact]
    public void TheUsageSaysWhatTheShiftAndAWithdrawalMeanWithEitherPrice()
    {
        string usage = string.Join(' ', Invoke().Output.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

        Assert.Contains("With \"costPer10Points\", as in the slices, it is percentage points on any anchor, such as some-anchor:-30@2.", usage, StringComparison.Ordinal);
        Assert.Contains("With \"odds\", it is whole fate points for or against a hinge, such as some-hinge:+2@5.", usage, StringComparison.Ordinal);
        Assert.Contains(
            "Percentage points come back in full. Of fate points on a hinge, those placed that day come back, and of the rest the share " +
            "that the scenario's \"fate.odds.withdrawal.returns\" gives, rounded down.",
            usage,
            StringComparison.Ordinal);
    }

    [Fact]
    public void TheSameShiftIsPercentagePointsOnASliceAndFatePointsWhereTheScenarioPricesThemByTheOdds()
    {
        // At seed 1 Strider joins at 85%, and the smoke rises at Scorchgate at an even chance, which two points make 4 to 1.
        var slice = Invoke("run", ScenarioPath, "--place", $"{Strider}:+2@5");
        var emberWar = Invoke("run", EmberWar.ScenarioPath, "--place", $"{Smoke}:+2@5");

        Assert.EndsWith(
            """
            Fate points: budget 12, spent 0.2, refunded 0, locked 0, unused 11.8.
            strider-joins-at-bree:+2@5 spent 0.2 on 29 September 3018 (tick 6), when the anchor rolled at 87% and fired.

            """.ReplaceLineEndings("\n"),
            slice.Output,
            StringComparison.Ordinal);
        Assert.EndsWith(
            """
            Fate points: budget 12, spent 2, refunded 0, lost 0, locked 0, unused 10.
            the-smoke-at-scorchgate:+2@5 spent 2 on 8 Sowing 412 (tick 7), when the anchor rolled at 80% and fired.

            """.ReplaceLineEndings("\n"),
            emberWar.Output,
            StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("run")]
    [InlineData("batch")]
    public void ARefusalSaysWhatTheShiftMeansInTheScenario(string command)
    {
        var slice = Invoke(command, ScenarioPath, "--place", $"{Strider}:+200");
        var pastTheLimit = Invoke(command, EmberWar.ScenarioPath, "--place", $"{Smoke}:+30@2");
        var notAHinge = Invoke(command, EmberWar.ScenarioPath, "--place", "the-margrave-yields:-1");

        Assert.Equal(
            (Program.PlacementError, "", $"The placement of +200 percentage points on '{Strider}' on tick 0: a placement shifts an anchor by 1 to 100 percentage points, up or down.\n"),
            slice);
        Assert.Equal(
            (Program.PlacementError, "", $"The placement of +30 points on '{Smoke}' on tick 2: a placement is 1 to 4 points, for or against.\n"),
            pastTheLimit);
        Assert.Equal(
            (Program.PlacementError, "", "The placement of -1 point on 'the-margrave-yields' on tick 0: 'the-margrave-yields' is not a hinge, and this scenario's fate points go only on hinges.\n"),
            notAHinge);
    }

    /// <summary>It's refused before any scenario is read, so it says what the shift is in either kind.</summary>
    [Fact]
    public void AMalformedPlacementIsToldWhatAShiftIsWithEitherPrice()
    {
        var (_, _, error) = Invoke("run", ScenarioPath, "--place", $"{Strider}:20");

        Assert.StartsWith(
            $"--place '{Strider}:20' is not <anchor>:<shift>[@<tick>], with the shift's sign, in percentage points, such as some-anchor:-30@2, " +
            "or in fate points where the scenario prices them by the odds, such as some-hinge:+2@5.\n",
            error,
            StringComparison.Ordinal);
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
            error);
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
        return (exit, output.ToString(), error.ToString().ReplaceLineEndings("\n"));
    }
}
