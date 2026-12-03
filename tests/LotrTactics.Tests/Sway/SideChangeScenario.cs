using LotrTactics.Core.Chronicles;
using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Armies;
using LotrTactics.Tests.Scenarios;
using static LotrTactics.Tests.Armies.LeaderScenario;

namespace LotrTactics.Tests.Sway;

/// <summary>
/// Builds scenarios for what a change of side does (spec "What a change of side does"): a
/// <see cref="LeaderScenario.JsonWithPeople"/> scenario on <see cref="TestScenario.TravelMap"/>, whose factions the
/// west (good, +100), the east (evil, -100) and the hillfolk (neutral, 0, unless the test says otherwise) are none of
/// them fixed, so an anchor's shift (<see cref="SwayScenario.Shift"/>) can move any of them. It has the templates for a
/// change of side, for an anchor making a character active again, for an army an anchor adds, and for the ending rule,
/// whose last stand lasts <see cref="LastStandDays"/> days so that one can close before the deadline on 30 September
/// 3018. Tests build its anchors with <see cref="SwayScenario.Anchor"/> and its armies with
/// <see cref="ArmyScenario.Army"/>.
/// </summary>
internal static class SideChangeScenario
{
    public const int LastStandDays = 2;

    /// <summary>
    /// The scenario fielding <paramref name="armies"/> with <paramref name="people"/> in its factions and companies, and
    /// <paramref name="places"/> giving places owners and fortifications. The hillfolk start at
    /// <paramref name="hillfolk"/>, and care about <paramref name="hillfolkCare"/>, if given.
    /// </summary>
    public static string Json(
        string[]? armies = null, Person[]? people = null, string[]? places = null, string? battles = null, int hillfolk = 0, string? hillfolkCare = null)
    {
        string json = WithArmyAppears(JsonWithPeople(armies ?? [], people ?? [], battles, places: places));
        string cares = hillfolkCare is null ? "" : $", \"cares\": [\"{hillfolkCare}\"]";
        json = TestScenario.Replace(json, "\"disposition\": 0 }", $"\"disposition\": {hillfolk}{cares} }}");
        json = TestScenario.Replace(json, TestScenario.Sides, TestScenario.SidesJson(joins: true, goodWins: true, evilWins: true));
        json = TestScenario.Replace(
            json,
            "\"start\": \"{date}: the run starts.\",",
            $$"""
            "start": "{date}: the run starts.",
                {{SwayScenario.SideTemplates}}
                "restored": "{date}: {character} is restored.",
            """);
        return TestScenario.Replace(
            json,
            "\"endConditions\": [",
            $$"""
            "endingRule": {
                "lastStandDays": {{LastStandDays}},
                "templates": {
                  "draw": "{date}: the run is a draw.",
                  "undecided": "{date}: the run ends undecided."
                }
              },
              "endConditions": [
            """);
    }

    /// <summary>Loads <paramref name="json"/> with <paramref name="anchors"/> beside <see cref="TestScenario.TravelMap"/>.</summary>
    public static Scenario Load(string json, params string[] anchors) => TestScenario.Load(json, TestScenario.TravelMap, anchors);

    /// <summary>
    /// <paramref name="army"/>, an <see cref="ArmyScenario.Army"/> with a goal to reach a place, striving to capture
    /// that place instead.
    /// </summary>
    public static string Capturing(string army) => TestScenario.Replace(army, "\"kind\": \"reachPlace\"", "\"kind\": \"capturePlace\"");

    /// <summary>The run's chronicle, each entry followed by the factions that know it, leaving out sightings.</summary>
    public static List<string> KnownWithoutSightings(Run run) =>
        [.. run.Chronicle.Entries.Where(e => !e.Text.Contains(" sight ", StringComparison.Ordinal)).Select(Known)];

    public static string Known(ChronicleEntry entry) => $"{entry.Text} [{string.Join(", ", entry.KnownTo)}]";
}
