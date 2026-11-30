using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Build;

namespace LotrTactics.Tests.Scenarios;

/// <summary>Writes a scenario file for one test into a fresh temporary directory and loads it.</summary>
internal static class TestScenario
{
    /// <summary>The Shire calendar from the repo's data, as a path a scenario file can reference.</summary>
    public static string ShireCalendar { get; } = RepoPaths.At("data", "calendars", "shire-reckoning.json").Replace('\\', '/');

    /// <summary>A scenario on the Shire calendar with one date end condition, for tests that vary only the dates.</summary>
    public static string Json(string start, string end) =>
        $$"""
        {
          "name": "Test scenario",
          "calendar": "{{ShireCalendar}}",
          "start": "{{start}}",
          "templates": { "start": "{date}: the run starts." },
          "endConditions": [
            { "kind": "date", "id": "deadline", "date": "{{end}}", "template": "{date}: the deadline passes." }
          ]
        }
        """;

    public static Scenario Load(string json)
    {
        var directory = Directory.CreateTempSubdirectory("lotr-tactics-test-");
        try
        {
            string path = Path.Combine(directory.FullName, "scenario.json");
            File.WriteAllText(path, json);
            return ScenarioFile.Load(path);
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }
}
