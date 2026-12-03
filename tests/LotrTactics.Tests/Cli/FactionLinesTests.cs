using LotrTactics.Cli;
using LotrTactics.Core.Runs;
using LotrTactics.Tests.Armies;
using LotrTactics.Tests.Scenarios;
using LotrTactics.Tests.Sway;
using static LotrTactics.Tests.Factions.SuccessionScenario;

namespace LotrTactics.Tests.Cli;

/// <summary>
/// <c>run</c> closes, after the army lines, with one line per faction that has a leader or whose disposition moved: its
/// disposition, its side and who leads it (spec "Batch report and CLI"). A faction's view closes only with that
/// faction's own line. The scenarios are <see cref="SuccessionScenario"/>s, where the realm is led by the king, then the
/// heir, then the nephew, the horde by the villain and the woods (+40, neutral) by the warden alone, with the templates
/// for a change of side, and dispositions moved by anchors' shifts.
/// </summary>
public sealed class FactionLinesTests : IDisposable
{
    private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory("lotr-tactics-cli-test-");

    public void Dispose() => _directory.Delete(recursive: true);

    [Fact]
    public void RunClosesWithEachFactionThatHasALeaderOrWhoseDispositionMovedWithItsDispositionSideAndLeader()
    {
        // The realm has no leader here, but its disposition moves; the woods are roused onto the good side on 25 September,
        // and from then on the warden, on it with them, pulls them 5 further each day, to 94 by the deadline.
        string path = Write(
            "",
            TestScenario.On("24 September 3018", "unrest", SwayScenario.Shift(Realm, -50)),
            TestScenario.On("25 September 3018", "rousing", SwayScenario.Shift(Woods, +24)));

        var (exit, output, error) = Invoke("run", path);

        Assert.Equal((Program.Success, ""), (exit, error));
        Assert.EndsWith(
            "30 September 3018: the deadline passes.\n" +
            "\n" +
            "The realm: disposition 50, good side, no leader.\n" +
            "The horde: disposition -100, evil side, led by The villain.\n" +
            "The woods: disposition 94, good side, led by The warden.\n",
            output,
            StringComparison.Ordinal);
    }

    [Fact]
    public void AFactionWithNoLeaderWhoseDispositionStayedPutGetsNoLine()
    {
        var (_, output, _) = Invoke("run", Write(""));

        Assert.EndsWith(
            "30 September 3018: the deadline passes.\n" +
            "\n" +
            "The horde: disposition -100, evil side, led by The villain.\n" +
            "The woods: disposition 40, neutral, led by The warden.\n",
            output,
            StringComparison.Ordinal);
    }

    [Fact]
    public void ASideIsPrintedByTheNameTheScenarioGivesIt()
    {
        string path = Write("");
        File.WriteAllText(
            path,
            File.ReadAllText(path)
                .Replace("{ \"id\": \"good\", \"name\": \"good\"", "{ \"id\": \"good\", \"name\": \"the realm's\"", StringComparison.Ordinal)
                .Replace("{ \"id\": \"evil\", \"name\": \"evil\"", "{ \"id\": \"evil\", \"name\": \"the dark\"", StringComparison.Ordinal));

        var (_, output, _) = Invoke("run", path);

        Assert.EndsWith(
            "\n\nThe horde: disposition -100, the dark side, led by The villain.\n" +
            "The woods: disposition 40, neutral, led by The warden.\n",
            output,
            StringComparison.Ordinal);
    }

    [Fact]
    public void AFactionThatChangedSideGetsALineEvenIfItsDispositionCameBackToWhereItStarted()
    {
        // The leaderless realm falls back to neutral at 29, then rejoins the good side at 100.
        string path = Write(
            "",
            TestScenario.On("24 September 3018", "despair", SwayScenario.Shift(Realm, -71)),
            TestScenario.On("26 September 3018", "hope", SwayScenario.Shift(Realm, +71)));

        var (_, output, _) = Invoke("run", path);

        Assert.Contains("\n\nThe realm: disposition 100, good side, no leader.\n", output, StringComparison.Ordinal);
    }

    [Fact]
    public void TheLinesNameTheLeaderWhoLeadsWhenTheRunEndsOrSayThatNoOneDoes()
    {
        // The king is succeeded by the heir; the warden has no one after him.
        string path = Write(
            RealmsLine,
            TestScenario.On("24 September 3018", "regicide", Kill("king")),
            TestScenario.On("25 September 3018", "felling", Kill("warden")));

        var (_, output, _) = Invoke("run", path);

        Assert.EndsWith(
            "\n\n" +
            "The realm: disposition 100, good side, led by The heir.\n" +
            "The horde: disposition -100, evil side, led by The villain.\n" +
            "The woods: disposition 40, neutral, no leader.\n",
            output,
            StringComparison.Ordinal);
    }

    [Fact]
    public void AFactionsViewClosesOnlyWithItsOwnLine()
    {
        string path = Write(RealmsLine, TestScenario.On("25 September 3018", "rousing", SwayScenario.Shift(Woods, +24)));

        var (_, output, _) = Invoke("run", path, "--faction", Woods);

        Assert.EndsWith("\n\nThe woods: disposition 94, good side, led by The warden.\n", output, StringComparison.Ordinal);
        Assert.DoesNotContain("The realm:", output, StringComparison.Ordinal);
        Assert.DoesNotContain("The horde:", output, StringComparison.Ordinal);
    }

    [Fact]
    public void AFactionsViewWithoutALineOfItsOwnGetsNoClosingLines()
    {
        string path = Write("", TestScenario.On("25 September 3018", "rousing", SwayScenario.Shift(Woods, +24)));

        var (_, output, _) = Invoke("run", path, "--faction", Realm);

        Assert.Equal(Run.Complete(TestScenario.Load(File.ReadAllText(path), TestScenario.TravelMap), seed: 1).Chronicle.ToText(Realm), output);
    }

    [Fact]
    public void TheFactionLinesComeAfterTheArmyLines()
    {
        // The hillfolk, with no leader, are moved from 0 to 20 on the first day.
        string json = TestScenario.WithAnchors(
            TestScenario.Replace(ArmyScenario.Json(armies: [ArmyScenario.Army("riders", "west", "ashford")]), TestScenario.Sides, TestScenario.JoinableSides).Replace(
                "\"templates\": {",
                "\"templates\": {\n    " + SwayScenario.SideTemplates + "\n    \"effectSkipped\": \"{date}: {anchor} passes {subject} by.\",",
                StringComparison.Ordinal),
            TestScenario.On("23 September 3018", "stirring", SwayScenario.Shift("hillfolk", +20)));
        File.WriteAllText(Path.Combine(_directory.FullName, "map.json"), TestScenario.TravelMap);
        string path = Path.Combine(_directory.FullName, "armies.json");
        File.WriteAllText(path, json);

        var (exit, output, error) = Invoke("run", path);

        Assert.Equal((Program.Success, ""), (exit, error));
        Assert.EndsWith(
            "30 September 3018: the deadline passes.\n" +
            "\n" +
            "The riders (The West): strength 1000, morale 80, at Ashford.\n" +
            "\n" +
            "The Hillfolk: disposition 20, neutral, no leader.\n",
            output,
            StringComparison.Ordinal);
    }

    [Fact]
    public void WithMoreThanTwoSidesEachLineGivesTheDispositionTowardEachSideInDeclarationOrderByItsName()
    {
        // The fixed West, led by the warden, leans +80 toward the Sun. On the first day the Woodfolk move 30 toward the
        // Moon, and so 30 away from the Storm, hostile to it. The East neither has a leader nor moves.
        string json = SwayScenario.Led(ThreeSideScenario.Json(fixedFactions: [SwayScenario.West]), SwayScenario.West);
        string path = WriteScenario(TestScenario.WithAnchors(json, SwayScenario.Anchor("stirring", ThreeSideScenario.ShiftToward(SwayScenario.Woodfolk, "moon", 30))));

        var (exit, output, error) = Invoke("run", path);

        Assert.Equal((Program.Success, ""), (exit, error));
        Assert.EndsWith(
            "30 September 3018: the deadline passes.\n" +
            "\n" +
            "The West: disposition 80 toward the Sun, 0 toward the Moon, 0 toward the Storm, the Sun side, led by The warden.\n" +
            "The Woodfolk: disposition 0 toward the Sun, 30 toward the Moon, -30 toward the Storm, neutral, no leader.\n",
            output,
            StringComparison.Ordinal);
    }

    [Fact]
    public void TwoSidesThatHaveMadePeaceGetTheDispositionTowardEachSide()
    {
        // The good and evil sides make peace on the first day, so a disposition toward one no longer says the other.
        string path = WriteScenario(TestScenario.WithAnchors(
            ThreeSides.WithHostilityTemplates(Json("")),
            TestScenario.On("23 September 3018", "truce", ThreeSides.SetHostility("good", "evil", hostile: false))));

        var (exit, output, error) = Invoke("run", path);

        Assert.Equal((Program.Success, ""), (exit, error));
        Assert.EndsWith(
            "\n\nThe horde: disposition -100 toward good, 100 toward evil, evil side, led by The villain.\n" +
            "The woods: disposition 40 toward good, -40 toward evil, neutral, led by The warden.\n",
            output,
            StringComparison.Ordinal);
    }

    [Fact]
    public void TwoSidesAtWarAgainGetTheDispositionTowardEachSideWhereItMovedInThePeace()
    {
        // In the peace, the woods moving 70 toward evil leaves their disposition toward good where it was, so once the two
        // are hostile again, one no longer says the other. The horde never moved.
        string path = WriteScenario(TestScenario.WithAnchors(
            ThreeSides.WithHostilityTemplates(Json("")),
            TestScenario.On("23 September 3018", "truce", ThreeSides.SetHostility("good", "evil", hostile: false)),
            TestScenario.On("24 September 3018", "gifts", """{ "kind": "shiftDisposition", "faction": "woods", "toward": "evil", "by": 70 }"""),
            TestScenario.On("25 September 3018", "war", ThreeSides.SetHostility("good", "evil", hostile: true))));

        var (exit, output, error) = Invoke("run", path);

        Assert.Equal((Program.Success, ""), (exit, error));
        Assert.EndsWith(
            "\n\nThe horde: disposition -100, evil side, led by The villain.\n" +
            "The woods: disposition 40 toward good, 30 toward evil, neutral, led by The warden.\n",
            output,
            StringComparison.Ordinal);
    }

    [Fact]
    public void TheUsageDescribesTheFactionLines()
    {
        var (_, output, _) = Invoke("help");

        Assert.Contains(
            "Then each faction with a leader, or\n          whose disposition moved, has its disposition, side and leader (only the faction's own\n          line in its view), and a run with placements ends with an account of Fate's points.",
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

    /// <summary>Writes <paramref name="json"/> beside the travel map, and returns its path.</summary>
    private string WriteScenario(string json)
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
