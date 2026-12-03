using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Build;

namespace LotrTactics.Tests.Scenarios;

/// <summary>
/// A scenario, and the calendar, map and incidents it references, read from text rather than from paths, as the browser
/// must (ADR-0004, amendment of December 2026). The scenarios are the fixtures, the slices' and the invented test world's, each a folder laid out as data/ is.
/// </summary>
public class ScenarioTextTests
{
    private static readonly string[] SliceNames = ["road-to-rivendell", "helms-deep", "rohan-and-the-ents", "the-ember-war"];

    /// <summary>
    /// Every fixture's files, by slice and then by their path in the slice's folder, read up front so that reading a
    /// scenario touches no file.
    /// </summary>
    private static Dictionary<string, Dictionary<string, string>> FixtureTexts { get; } =
        SliceNames.ToDictionary(
            slice => slice,
            slice => Directory.EnumerateFiles(RepoPaths.Fixture(slice), "*.json", SearchOption.AllDirectories)
                .ToDictionary(path => Path.GetRelativePath(RepoPaths.Fixture(slice), path).Replace('\\', '/'), File.ReadAllText, StringComparer.Ordinal),
            StringComparer.Ordinal);

    public static TheoryData<string> Slices => [.. SliceNames];

    [Theory]
    [MemberData(nameof(Slices))]
    public void ReadingASliceScenarioFromTextGivesTheScenarioLoadingItGives(string slice)
    {
        var loaded = ScenarioFile.Load(RepoPaths.Fixture(slice, "scenarios", slice + ".json"));

        var read = ScenarioFile.Parse($"scenarios/{slice}.json", path => Text(slice, path));

        Assert.Equivalent(loaded, read, strict: true);
        Assert.Equal(Run.Complete(loaded, seed: 1).Chronicle.ToText(), Run.Complete(read, seed: 1).Chronicle.ToText());
    }

    /// <summary>The order of the lists is the same, and so is everything else but the arcs, which only a listed file can name.</summary>
    [Theory]
    [MemberData(nameof(Slices))]
    public void ASliceScenarioSplitIntoAFolderIsTheSameScenario(string slice)
    {
        string path = RepoPaths.Fixture(slice, "scenarios", slice + ".json");

        var split = ScenarioFolder.Split(path).Load();

        Assert.DoesNotContain(split.Anchors, a => a.Arc is null);
        Assert.Equivalent(ScenarioFile.Load(path), split with { Anchors = [.. split.Anchors.Select(a => a with { Arc = null })] }, strict: true);
    }

    [Theory]
    [InlineData("calendars/shire-reckoning.json", "calendar")]
    [InlineData("maps/westfold.json", "map")]
    [InlineData("incidents/westfold.json", "incidents")]
    public void AReferencedFileTheReaderDoesNotHaveIsNamed(string missing, string what)
    {
        var e = Assert.Throws<ScenarioException>(() => ScenarioFile.Parse("scenarios/helms-deep.json", path => Text("helms-deep", path, missing)));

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
            return Text("helms-deep", path);
        });

        Assert.Equal(
            [
                name,
                ScenarioFile.Resolve(name, "../calendars/shire-reckoning.json"),
                ScenarioFile.Resolve(name, "../maps/westfold.json"),
                ScenarioFile.Resolve(name, "../incidents/westfold.json"),
            ],
            asked);
        Assert.Equal(asked[1..], ScenarioFile.References(name, Text("helms-deep", name)!));
        Assert.Equal(Path.GetFullPath("maps/westfold.json"), ScenarioFile.Resolve(name, "../maps/westfold.json"));
    }

    /// <summary>
    /// The text of a path the scenario file asked for, from <paramref name="slice"/>'s fixture without
    /// <paramref name="missing"/>. References come resolved to full paths, so they are taken back to paths relative to the
    /// current directory, which the scenario's own name was relative to.
    /// </summary>
    private static string? Text(string slice, string path, string? missing = null)
    {
        string file = Path.GetRelativePath(Environment.CurrentDirectory, path).Replace('\\', '/');
        return file == missing ? null : FixtureTexts[slice].GetValueOrDefault(file);
    }
}
