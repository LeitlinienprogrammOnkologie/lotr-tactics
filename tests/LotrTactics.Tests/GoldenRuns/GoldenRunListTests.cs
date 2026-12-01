using LotrTactics.Core.Placements;

namespace LotrTactics.Tests.GoldenRuns;

/// <summary>
/// golden-runs.json defines every golden run, once, for the .NET tests and for the check that plays them in the browser's
/// WebAssembly build (web/scripts/golden.ts).
/// </summary>
public class GoldenRunListTests
{
    [Fact]
    public void EveryGoldenFileHasOneRunAndEveryRunAGoldenFile()
    {
        var files = Directory.EnumerateFiles(GoldenRun.Folder, "*.txt").Select(Path.GetFileName).Order(StringComparer.Ordinal);

        Assert.Equal(files, GoldenRun.All.Select(r => r.File).Order(StringComparer.Ordinal));
    }

    [Fact]
    public void AGoldenRunsFateInputsAreReadInOrderAndGivenToTheCliAsTheyAreGivenToRuns()
    {
        var run = GoldenRun.Named("helms-deep.seed-1.placements.txt");

        Assert.Equal((ulong)1, run.Seed);
        Assert.Equal(
            [new Placement("hornburg-stormed", +30, 0), new Withdrawal("hornburg-stormed", 1), new Placement("huorns-gather", -50, 1), new Placement("dawn-at-the-hornburg", +10, 3)],
            run.Fate);
        Assert.Equal(
            ["run", HelmsDeep.ScenarioPath, "--seed", "1", "--place", "hornburg-stormed:+30@0", "--withdraw", "hornburg-stormed@1", "--place", "huorns-gather:-50@1", "--place", "dawn-at-the-hornburg:+10@3"],
            run.CliArguments);
    }
}
