using System.Text.Json.Nodes;
using LotrTactics.Core.Scenarios;

namespace LotrTactics.Tests.Scenarios;

/// <summary>
/// A scenario in a folder (spec "Scenarios in folders"), as texts: its scenario.json, the files that lists, and those it
/// references, each by its path in the folder. It's read through <see cref="ScenarioFile.Parse"/>, as the browser reads
/// one, so nothing can list a directory.
/// </summary>
internal sealed class ScenarioFolder
{
    /// <summary>The lists a listed file may hold a part of. All else stays in scenario.json.</summary>
    private static readonly string[] Lists = ["factions", "characters", "companies", "items", "places", "armies", "anchors"];

    private readonly Dictionary<string, string> _texts;

    private ScenarioFolder(Dictionary<string, string> texts) => _texts = texts;

    /// <summary>The scenario.json every folder is read from. There is no such file on disk: its text, and its folder's, are <see cref="Texts"/>.</summary>
    public static string ScenarioPath { get; } = Path.GetFullPath("folder-test/scenario.json");

    /// <summary>Each file's text, by its path in the folder, such as "people/west.json".</summary>
    public IReadOnlyDictionary<string, string> Texts => _texts;

    /// <summary>
    /// The folder whose scenario.json is the single-file scenario <paramref name="json"/> with its lists taken out, if it has
    /// any, and <paramref name="listed"/> listed in their place, in order.
    /// </summary>
    public static ScenarioFolder Of(string json, params (string Name, string Text)[] listed)
    {
        var scenario = JsonNode.Parse(json)!.AsObject();
        foreach (string list in Lists)
        {
            scenario.Remove(list);
        }

        scenario["files"] = new JsonArray([.. listed.Select(f => (JsonNode)f.Name)]);
        var texts = listed.ToDictionary(f => f.Name, f => f.Text, StringComparer.Ordinal);
        texts["scenario.json"] = scenario.ToJsonString();
        return new ScenarioFolder(texts);
    }

    /// <summary>
    /// The single-file scenario at <paramref name="path"/> as a folder: each of its lists is halved between two files, the
    /// first half in the first, and the halves of its anchors name arcs of their own. The order of each list, and so the
    /// scenario, is the same. What it references is where it was.
    /// </summary>
    public static ScenarioFolder Split(string path)
    {
        var scenario = JsonNode.Parse(File.ReadAllText(path))!.AsObject();
        scenario["calendar"] = ScenarioFile.Resolve(path, scenario["calendar"]!.GetValue<string>());
        scenario["map"] = ScenarioFile.Resolve(path, scenario["map"]!.GetValue<string>());
        if (scenario["incidents"] is { } incidents)
        {
            incidents["file"] = ScenarioFile.Resolve(path, incidents["file"]!.GetValue<string>());
        }

        var files = new List<(string Name, string Text)>();
        foreach (string list in Lists.Where(list => scenario[list] is JsonArray { Count: > 0 }))
        {
            List<JsonNode> elements = [.. scenario[list]!.AsArray().Select(element => element!.DeepClone())];
            foreach (var (half, part) in elements.Chunk((elements.Count + 1) / 2).Index())
            {
                var file = new JsonObject { [list] = new JsonArray(part) };
                if (list == "anchors")
                {
                    file["arc"] = $"Arc {half + 1}";
                }

                files.Add(($"{list}/{half + 1}.json", file.ToJsonString()));
            }
        }

        return Of(scenario.ToJsonString(), [.. files]);
    }

    /// <summary>This folder with the file <paramref name="name"/>, new or changed, holding <paramref name="text"/>.</summary>
    public ScenarioFolder With(string name, string text) => new(new(_texts, StringComparer.Ordinal) { [name] = text });

    /// <summary>This folder with <paramref name="what"/>, which must be in the file <paramref name="name"/>, replaced by <paramref name="with"/>.</summary>
    public ScenarioFolder Replace(string name, string what, string with) => With(name, TestScenario.Replace(_texts[name], what, with));

    /// <summary>Writes the folder's files under <paramref name="directory"/>, for a reader of paths, such as the command line.</summary>
    public void WriteTo(string directory)
    {
        foreach (var (name, text) in _texts)
        {
            string path = Path.Combine(directory, name);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, text);
        }
    }

    public Scenario Load() => ScenarioFile.Parse(ScenarioPath, Read);

    /// <summary>The text at <paramref name="path"/>: the folder's, or for a path outside it, such as the calendar's, the file's there.</summary>
    public string? Read(string path)
    {
        string name = Path.GetRelativePath(Path.GetDirectoryName(ScenarioPath)!, path).Replace('\\', '/');
        return _texts.GetValueOrDefault(name) ?? (File.Exists(path) ? File.ReadAllText(path) : null);
    }
}
