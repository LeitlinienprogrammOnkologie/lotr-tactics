using System.Text.Json.Nodes;
using LotrTactics.Core.Factions;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Build;

namespace LotrTactics.Tests.WarOfTheRing;

/// <summary>
/// The War of the Ring's scenario, data/scenarios/war-of-the-ring/ (milestone 5's spec, "The starting world, 23 September
/// 3018"), loaded once for the tests that read it. It is never changed, so tests in parallel can share it.
/// </summary>
internal static class WarOfTheRing
{
    public static string Folder { get; } = RepoPaths.At("data", "scenarios", "war-of-the-ring");

    public static string ScenarioPath { get; } = Path.Combine(Folder, "scenario.json");

    public static Scenario Scenario { get; } = ScenarioFile.Load(ScenarioPath);

    /// <summary>The Free Peoples' side, toward which the cast writes its dispositions.</summary>
    public static Side FreePeoples { get; } = Scenario.Sides.Declared.Single(s => s.Id == "free-peoples");

    /// <summary>Sauron's side, hostile to the Free Peoples'.</summary>
    public static Side Shadow { get; } = Scenario.Sides.Declared.Single(s => s.Id == "shadow");

    /// <summary>
    /// The War with the text of scenario.json changed by <paramref name="edit"/>, for a case that needs a control, the same
    /// war with one thing different, or something the war can't give yet, such as an anchor that brings the Ring to Sammath
    /// Naur. The files it lists, the map and the calendar are read as they are.
    /// </summary>
    public static Scenario With(Func<string, string> edit)
    {
        string path = Path.GetFullPath(ScenarioPath);
        string text = edit(File.ReadAllText(path));
        return ScenarioFile.Parse(path, file => Path.GetFullPath(file) == path ? text : File.Exists(file) ? File.ReadAllText(file) : null);
    }

    /// <summary>
    /// The war with <paramref name="anchors"/>, each written as in an anchor file, before its own anchors, in scenario.json:
    /// they have no arc, and roll before any of the war's on the same day.
    /// </summary>
    public static Scenario WithAnchorsFirst(params string[] anchors) =>
        With(text => text.Replace("  \"verdicts\": [", $"  \"anchors\": [ {string.Join(", ", anchors)} ],\n  \"verdicts\": [", StringComparison.Ordinal));

    /// <summary>
    /// The war's cast and armies alone, as tickets 25 and 26 left it: without its anchors (ticket 27), without the Ring and
    /// the verdicts that it decides, and without Mordor's belief that Frodo holds it, so that what the cast and the armies
    /// do in it is all their own.
    /// </summary>
    public static Scenario CastAndArmies => TheCastAndArmies.Value;

    private static readonly Lazy<Scenario> TheCastAndArmies = new(() => CastAndArmiesWith(text => text));

    /// <summary>
    /// The war's cast and armies alone (<see cref="CastAndArmies"/>), with the text of scenario.json changed by
    /// <paramref name="edit"/> as for <see cref="With"/>.
    /// </summary>
    public static Scenario CastAndArmiesWith(Func<string, string> edit)
    {
        string scenario = Path.GetFullPath(ScenarioPath);
        string factions = Path.GetFullPath(Path.Combine(Folder, "factions.json"));
        return ScenarioFile.Parse(scenario, file =>
            Path.GetFullPath(file) == scenario ? WithoutAnchorsOrRing(edit(File.ReadAllText(file)))
            : Path.GetFullPath(file) == factions ? WithoutBeliefs(File.ReadAllText(file))
            : File.Exists(file) ? File.ReadAllText(file) : null);
    }

    /// <summary>scenario.json without the files of the Ring and the anchors, and without its verdicts.</summary>
    private static string WithoutAnchorsOrRing(string text)
    {
        var scenario = JsonNode.Parse(text)!.AsObject();
        var files = scenario["files"]!.AsArray();
        foreach (var file in files.Where(f => f!.GetValue<string>() is "items.json" || f!.GetValue<string>().StartsWith("anchors/", StringComparison.Ordinal)).ToList())
        {
            files.Remove(file);
        }

        scenario.Remove("verdicts");
        return scenario.ToJsonString();
    }

    /// <summary>factions.json without any faction's beliefs, as only Mordor's of who holds the Ring are written.</summary>
    private static string WithoutBeliefs(string text)
    {
        var factions = JsonNode.Parse(text)!.AsObject();
        foreach (var faction in factions["factions"]!.AsArray())
        {
            faction!.AsObject().Remove("beliefs");
        }

        return factions.ToJsonString();
    }
}
