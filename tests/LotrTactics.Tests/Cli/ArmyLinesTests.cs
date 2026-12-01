using LotrTactics.Cli;
using LotrTactics.Core.Runs;
using LotrTactics.Tests.Scenarios;
using static LotrTactics.Tests.Armies.ArmyScenario;

namespace LotrTactics.Tests.Cli;

/// <summary>
/// <c>run</c> closes a scenario with armies with one line per army it fielded, after the chronicle and a blank line: its
/// strength, its morale and where it stands, or, for one that left the run, how it stood then and how, where and when it
/// left. A faction's view closes only with that faction's own armies.
/// </summary>
public sealed class ArmyLinesTests : IDisposable
{
    private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory("lotr-tactics-cli-test-");

    public void Dispose() => _directory.Delete(recursive: true);

    /// <summary>
    /// The raiders reach Brookend before the deadline; the riders, at a march pace of 7, are still on the way to Coldwell.
    /// </summary>
    private string Scenario =>
        Write(Json(armies: [
            Army("raiders", "east", "ashford", strength: 2000, morale: 70, goes: "brookend"),
            Army("riders", "west", "dunmere", strength: 600, morale: 92.5, marchPace: 7, goes: "coldwell")]));

    [Fact]
    public void RunClosesWithEachArmysStrengthMoraleAndPlaceOrRoute()
    {
        var (exit, output, error) = Invoke("run", Scenario);

        Assert.Equal(Program.Success, exit);
        Assert.Empty(error);
        Assert.EndsWith(
            "30 September 3018: the deadline passes.\n" +
            "\n" +
            "The raiders (The East): strength 2000, morale 70, at Brookend.\n" +
            "The riders (The West): strength 600, morale 92.5, on the way from Dunmere to Coldwell.\n",
            output,
            StringComparison.Ordinal);
    }

    [Fact]
    public void AFactionsViewClosesOnlyWithItsOwnArmies()
    {
        var (_, output, _) = Invoke("run", Scenario, "--faction", "west");

        Assert.EndsWith(
            "30 September 3018: the deadline passes.\n" +
            "\n" +
            "The riders (The West): strength 600, morale 92.5, on the way from Dunmere to Coldwell.\n",
            output,
            StringComparison.Ordinal);
        Assert.DoesNotContain("raiders", output, StringComparison.Ordinal);
    }

    [Fact]
    public void RunClosesWithTheArmiesThatLeftTheRunTooSayingHowAndWhenAndHowTheyStoodThen()
    {
        // Without noise, at a casualty rate of 0.5, the guard's 1000 destroy the raiders' 300 on the first day, and lose
        // 150 and 15 morale doing it.
        string path = Write(Json(
            armies: [Army("guard", "west", "brookend", morale: 100), Army("raiders", "east", "brookend", strength: 300, morale: 100)],
            battles: BattleSection(casualtyRate: 0.5, noise: 0)));

        var (_, all, _) = Invoke("run", path);
        var (_, east, _) = Invoke("run", path, "--faction", "east");

        Assert.EndsWith(
            "30 September 3018: the deadline passes.\n" +
            "\n" +
            "The guard (The West): strength 850, morale 85, at Brookend.\n" +
            "The raiders (The East): strength 0, morale 0, destroyed at Brookend on 23 September 3018.\n",
            all,
            StringComparison.Ordinal);
        Assert.EndsWith(
            "\n\nThe raiders (The East): strength 0, morale 0, destroyed at Brookend on 23 September 3018.\n",
            east,
            StringComparison.Ordinal);
    }

    [Fact]
    public void AFactionWithoutArmiesGetsNoClosingLines()
    {
        string path = Scenario;

        var (_, output, _) = Invoke("run", path, "--faction", "hillfolk");

        Assert.Equal(Run.Complete(Load(File.ReadAllText(path)), seed: 1).Chronicle.ToText("hillfolk"), output);
    }

    [Fact]
    public void AScenarioWithoutArmiesGetsNoClosingLines()
    {
        string path = Write(Json());

        var (_, output, _) = Invoke("run", path);

        Assert.Equal(Run.Complete(Load(File.ReadAllText(path)), seed: 1).Chronicle.ToText(), output);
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
