using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Build;

namespace LotrTactics.Tests.GoldenRuns;

/// <summary>The milestone-2 scenario, data/scenarios/helms-deep.json (spec "Map and scenario data").</summary>
internal static class HelmsDeep
{
    public const string Rohan = "rohan";

    public const string FreePeoples = "free-peoples";

    public const string Isengard = "isengard";

    public static string ScenarioPath { get; } = RepoPaths.At("data", "scenarios", "helms-deep.json");

    public static Scenario Scenario { get; } = ScenarioFile.Load(ScenarioPath);
}
