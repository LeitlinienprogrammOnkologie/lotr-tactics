using LotrTactics.Core.Factions;
using LotrTactics.Core.Runs;
using LotrTactics.Tests.Scenarios;

namespace LotrTactics.Tests.Sway;

/// <summary>
/// A <see cref="SwayScenario"/> with three sides instead of two (spec "Testing Decisions"): the sun and the moon, allied,
/// and the storm, hostile to both, declared in that order, each with its template for a faction joining it. Each faction
/// gives its dispositions as a map from side ids to numbers (<c>"dispositions"</c>), and a side it leaves out is 0.
/// Everything else is the sway scenario's: the west's warden at Ashford, the east's raider at Coldwell and the woodfolk's
/// elder at Dunmere, nobody moving, the run ending a week after its start, and armies, if any, with the templates they
/// need, the end of a battle telling each side's losses.
/// </summary>
internal static class ThreeSideScenario
{
    public const string SunId = "sun";

    public const string MoonId = "moon";

    public const string StormId = "storm";

    public static Side Sun { get; } = new(SunId, "the Sun");

    public static Side Moon { get; } = new(MoonId, "the Moon");

    public static Side Storm { get; } = new(StormId, "the Storm");

    /// <summary>The three sides, the sun and the moon allied and the storm hostile to both, as a scenario declares them.</summary>
    public const string SidesJson =
        """
        "sides": [
            { "id": "sun", "name": "the Sun", "templates":{ "joins": "{date}: {faction} join the Sun." } },
            { "id": "moon", "name": "the Moon", "templates":{ "joins": "{date}: {faction} join the Moon." } },
            { "id": "storm", "name": "the Storm", "templates":{ "joins": "{date}: {faction} join the Storm." } }
          ],
          "hostility": [ ["sun", "storm"], ["moon", "storm"] ],
        """;

    /// <summary>
    /// The scenario, each faction with the dispositions given as a JSON object, such as <c>{ "sun": 70 }</c>, and the
    /// rest as <see cref="SwayScenario.Json"/> takes them.
    /// </summary>
    public static string Json(
        string west = """{ "sun": 80 }""",
        string east = """{ "storm": 80 }""",
        string woodfolk = "{}",
        string[]? fixedFactions = null,
        (string Faction, string[] Places)[]? cares = null,
        string[]? armies = null)
    {
        string json = SwayScenario.Json(west: 1, east: 2, woodfolk: 3, fixedFactions: fixedFactions, cares: cares, armies: armies);
        json = TestScenario.Replace(json, TestScenario.JoinableSides, SidesJson);
        if (armies is not null)
        {
            json = TestScenario.Replace(json, "the good side lost {losses:good} and the evil side {losses:evil}.", "the sun lost {losses:sun}, the moon {losses:moon} and the storm {losses:storm}.");
        }

        json = TestScenario.Replace(json, "\"members\": [\"warden\"], \"disposition\": 1", $"\"members\": [\"warden\"], \"dispositions\": {west}");
        json = TestScenario.Replace(json, "\"members\": [\"raider\"], \"disposition\": 2", $"\"members\": [\"raider\"], \"dispositions\": {east}");
        return TestScenario.Replace(json, "\"members\": [\"elder\"], \"disposition\": 3", $"\"members\": [\"elder\"], \"dispositions\": {woodfolk}");
    }

    /// <summary>A shift-a-disposition effect: <paramref name="faction"/> moves toward the side <paramref name="side"/> by <paramref name="by"/>.</summary>
    public static string ShiftToward(string faction, string side, int by) =>
        $$"""{ "kind": "shiftDisposition", "faction": "{{faction}}", "toward": "{{side}}", "by": {{by}} }""";

    /// <summary>A shift-a-disposition effect: <paramref name="faction"/> moves away from the side <paramref name="side"/> by <paramref name="by"/>.</summary>
    public static string ShiftAwayFrom(string faction, string side, int by) =>
        $$"""{ "kind": "shiftDisposition", "faction": "{{faction}}", "awayFrom": "{{side}}", "by": {{by}} }""";

    /// <summary><paramref name="faction"/>'s dispositions in <paramref name="run"/> now, toward the sun, the moon and the storm.</summary>
    public static (int Sun, int Moon, int Storm) Leaning(Run run, string faction) =>
        (run.DispositionOf(faction, Sun), run.DispositionOf(faction, Moon), run.DispositionOf(faction, Storm));
}
