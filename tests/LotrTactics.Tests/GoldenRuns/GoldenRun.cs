using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using LotrTactics.Core.Placements;
using LotrTactics.Tests.Build;

namespace LotrTactics.Tests.GoldenRuns;

/// <summary>
/// A golden run (design §15) as golden-runs.json, next to the golden files, defines it: the file that pins it, the
/// scenario, the seed and Fate's inputs. The .NET golden-run tests read it, and so does web/scripts/golden.ts, which
/// plays the same runs through the core in WebAssembly, so each run is defined once.
/// </summary>
/// <param name="File">The golden file's name in this folder.</param>
/// <param name="Scenario">
/// The slice's name, its fixture folder's and its scenario file's, without ".json". Or, for a scenario of the repository's own
/// data, such as the War of the Ring, the name of its folder in data/scenarios/, which holds its scenario.json.
/// </param>
/// <param name="RolledAt">
/// The exact probabilities its test pins anchors to have rolled at, where Fate's points were worked out with a power
/// (ADR-0010). The chronicle would hardly show a last bit that differed in WebAssembly, so the browser's check compares these.
/// </param>
/// <param name="Snapshot">
/// Part of the run's snapshot as JSON, or null if its test pins none: some <c>"anchors"</c> and <c>"fate"</c> on
/// <c>"tick"</c>, with Fate's inputs for that tick made. The browser's check compares it with what the browser's exports give.
/// </param>
internal sealed record GoldenRun(
    string File,
    string Scenario,
    ulong Seed,
    IReadOnlyList<FateInput> Fate,
    IReadOnlyList<(string Anchor, double Probability)> RolledAt,
    JsonObject? Snapshot)
{
    public static string Folder { get; } = RepoPaths.At("tests", "LotrTactics.Tests", "GoldenRuns");

    /// <summary>Every golden run, in the order golden-runs.json lists them.</summary>
    public static IReadOnlyList<GoldenRun> All { get; } = Read(Path.Combine(Folder, "golden-runs.json"));

    /// <summary>Whether the scenario is one of the frozen slices or the invented world, under the tests' fixtures, rather than in data/.</summary>
    public bool IsFixture => Directory.Exists(RepoPaths.Fixture(Scenario));

    public string ScenarioPath =>
        IsFixture ? RepoPaths.Fixture(Scenario, "scenarios", Scenario + ".json") : RepoPaths.At("data", "scenarios", Scenario, "scenario.json");

    /// <summary>The golden file's text, with line endings as the command line writes them whatever git did on checkout.</summary>
    public string Output => System.IO.File.ReadAllText(Path.Combine(Folder, File)).ReplaceLineEndings("\n");

    /// <summary>The chronicle: the golden file up to its first blank line, before the command line's own reports.</summary>
    public string Chronicle
    {
        get
        {
            string output = Output;
            int blank = output.IndexOf("\n\n", StringComparison.Ordinal);
            return blank < 0 ? output : output[..(blank + 1)];
        }
    }

    /// <summary>The command line that prints the golden file: <c>run</c>, the scenario, the seed, and Fate's inputs.</summary>
    public string[] CliArguments =>
    [
        "run", ScenarioPath, "--seed", Seed.ToString(CultureInfo.InvariantCulture),
        .. Fate.SelectMany(input => input switch
        {
            Placement p => new[] { "--place", $"{p.Anchor}:{p.Shift.ToString("+0;-0", CultureInfo.InvariantCulture)}@{p.Tick}" },
            _ => ["--withdraw", $"{input.Anchor}@{input.Tick}"],
        }),
    ];

    public static GoldenRun Named(string file) => All.Single(r => r.File == file);

    private static List<GoldenRun> Read(string path)
    {
        using var document = JsonDocument.Parse(System.IO.File.ReadAllText(path));
        return [.. document.RootElement.EnumerateArray().Select(run => new GoldenRun(
            run.GetProperty("file").GetString()!,
            run.GetProperty("scenario").GetString()!,
            ulong.Parse(run.GetProperty("seed").GetString()!, CultureInfo.InvariantCulture),
            [.. run.GetProperty("fate").EnumerateArray().Select(Input)],
            run.TryGetProperty("rolledAt", out var rolledAt)
                ? [.. rolledAt.EnumerateArray().Select(r => (r.GetProperty("anchor").GetString()!, r.GetProperty("probability").GetDouble()))]
                : [],
            run.TryGetProperty("snapshot", out var snapshot) ? JsonObject.Create(snapshot.Clone()) : null))];
    }

    private static FateInput Input(JsonElement input) =>
        input.TryGetProperty("place", out var place)
            ? new Placement(place.GetString()!, input.GetProperty("shift").GetInt32(), input.GetProperty("tick").GetInt32())
            : new Withdrawal(input.GetProperty("withdraw").GetString()!, input.GetProperty("tick").GetInt32());
}
