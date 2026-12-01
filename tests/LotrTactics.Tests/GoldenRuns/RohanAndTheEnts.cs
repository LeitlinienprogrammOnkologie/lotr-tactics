using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Build;

namespace LotrTactics.Tests.GoldenRuns;

/// <summary>
/// The milestone-3 scenario, data/scenarios/rohan-and-the-ents.json (spec "Map and scenario data"): its path, its
/// factions' ids, and the dates of its ticks.
/// </summary>
internal static class RohanAndTheEnts
{
    public const string Rohan = "rohan";

    public const string FreePeoples = "free-peoples";

    public const string Isengard = "isengard";

    public const string Fangorn = "fangorn";

    public static string ScenarioPath { get; } = RepoPaths.At("data", "scenarios", "rohan-and-the-ents.json");

    public static Scenario Scenario { get; } = ScenarioFile.Load(ScenarioPath);

    /// <summary>The date of <paramref name="tick"/>, as the scenario's calendar writes it: tick 0 is 30 February 3019.</summary>
    public static string DateOf(int tick)
    {
        var date = Scenario.Start;
        for (int i = 0; i < tick; i++)
        {
            date = Scenario.Calendar.NextDay(date);
        }

        return Scenario.Calendar.Format(date);
    }
}
