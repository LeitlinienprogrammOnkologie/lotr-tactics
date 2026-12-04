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
    /// The War with the text of scenario.json changed by <paramref name="edit"/>, for a case that needs a control: the same
    /// war with one thing different. The files it lists, the map and the calendar are read as they are.
    /// </summary>
    public static Scenario With(Func<string, string> edit)
    {
        string path = Path.GetFullPath(ScenarioPath);
        string text = edit(File.ReadAllText(path));
        return ScenarioFile.Parse(path, file => Path.GetFullPath(file) == path ? text : File.ReadAllText(file));
    }
}
