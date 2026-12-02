using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Build;

namespace LotrTactics.Tests.Scenarios;

/// <summary>
/// A scenario, and the calendar and map it references, read from text rather than from paths, as the browser must
/// (ADR-0004, amendment of December 2026).
/// </summary>
public class ScenarioTextTests
{
    /// <summary>The repo's data files by their path under data/, read up front so that reading a scenario touches no file.</summary>
    private static Dictionary<string, string> DataTexts { get; } =
        Directory.EnumerateFiles(RepoPaths.At("data"), "*.json", SearchOption.AllDirectories)
            .ToDictionary(path => Path.GetRelativePath(RepoPaths.At("data"), path).Replace('\\', '/'), File.ReadAllText, StringComparer.Ordinal);

    public static TheoryData<string> SliceScenarios => ["road-to-rivendell.json", "helms-deep.json", "rohan-and-the-ents.json"];

    [Theory]
    [MemberData(nameof(SliceScenarios))]
    public void ReadingASliceScenarioFromTextGivesTheScenarioLoadingItGives(string file)
    {
        var loaded = ScenarioFile.Load(RepoPaths.At("data", "scenarios", file));

        var read = ScenarioFile.Parse("scenarios/" + file, path => DataText(path));

        Assert.Equivalent(loaded, read, strict: true);
        Assert.Equal(Run.Complete(loaded, seed: 1).Chronicle.ToText(), Run.Complete(read, seed: 1).Chronicle.ToText());
    }

    [Theory]
    [InlineData("calendars/shire-reckoning.json", "calendar")]
    [InlineData("maps/westfold.json", "map")]
    public void AReferencedFileTheReaderDoesNotHaveIsNamed(string missing, string what)
    {
        var e = Assert.Throws<ScenarioException>(() => ScenarioFile.Parse("scenarios/helms-deep.json", path => DataText(path, missing)));

        Assert.Equal($"Could not find the {what} file '{Path.GetFullPath(missing)}'.", e.Message);
    }

    [Fact]
    public void TheReaderIsAskedForTheScenarioThenForItsCalendarMapAndIncidentsAsResolveResolvesThem()
    {
        const string name = "scenarios/helms-deep.json";
        var asked = new List<string>();

        ScenarioFile.Parse(name, path =>
        {
            asked.Add(path);
            return DataText(path);
        });

        Assert.Equal(
            [
                name,
                ScenarioFile.Resolve(name, "../calendars/shire-reckoning.json"),
                ScenarioFile.Resolve(name, "../maps/westfold.json"),
                ScenarioFile.Resolve(name, "../incidents/westfold.json"),
            ],
            asked);
        Assert.Equal(Path.GetFullPath("maps/westfold.json"), ScenarioFile.Resolve(name, "../maps/westfold.json"));
    }

    /// <summary>
    /// The text of a path the scenario file asked for, from <see cref="DataTexts"/> without <paramref name="missing"/>.
    /// References come resolved to full paths, so they are taken back to paths relative to the current directory, which
    /// the scenario's own name was relative to.
    /// </summary>
    private static string? DataText(string path, string? missing = null)
    {
        string file = Path.GetRelativePath(Environment.CurrentDirectory, path).Replace('\\', '/');
        return file == missing ? null : DataTexts.GetValueOrDefault(file);
    }
}
