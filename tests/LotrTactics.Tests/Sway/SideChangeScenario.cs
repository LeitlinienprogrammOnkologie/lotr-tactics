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
/// them fixed, so an anchor's shift (<see cref="Shift"/>) can move any of them. It has the templates for a change of
/// side, for an anchor making a character active again, for an army an anchor adds, and for the ending rule, whose last
/// stand lasts <see cref="LastStandDays"/> days so that one can close before the deadline on 30 September 3018.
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
        json = Replace(json, "\"disposition\": 0 }", $"\"disposition\": {hillfolk}{cares} }}");
        json = Replace(
            json,
            "\"start\": \"{date}: the run starts.\",",
            $$"""
            "start": "{date}: the run starts.",
                {{SwayScenario.SideTemplates}}
                "restored": "{date}: {character} is restored.",
            """);
        return Replace(
            json,
            "\"endConditions\": [",
            $$"""
            "endingRule": {
                "lastStandDays": {{LastStandDays}},
                "templates": {
                  "goodWins": "{date}: the good side wins.",
                  "evilWins": "{date}: the evil side wins.",
                  "draw": "{date}: the run is a draw.",
                  "undecided": "{date}: the run ends undecided."
                }
              },
              "endConditions": [
            """);
    }

    /// <summary>Loads <paramref name="json"/> with <paramref name="anchors"/> beside <see cref="TestScenario.TravelMap"/>.</summary>
    public static Scenario Load(string json, params string[] anchors) => LeaderScenario.Load(json, anchors);

    /// <summary>
    /// An anchor that always fires on <paramref name="day"/> of September 3018, with <paramref name="effects"/>. Its entry
    /// reads "{date}: {id} fires.".
    /// </summary>
    public static string Anchor(string id, string effects, int day) => SwayScenario.Anchor(id, effects, day);

    /// <summary>A shift-a-disposition effect: <paramref name="faction"/>'s disposition moves by <paramref name="by"/>.</summary>
    public static string Shift(string faction, int by) => SwayScenario.Shift(faction, by);

    /// <inheritdoc cref="ArmyScenario.Army"/>
    public static string Army(string id, string faction, string at, int strength = 1000, double morale = 80, string? goes = null) =>
        ArmyScenario.Army(id, faction, at, strength, morale, goes: goes);

    /// <inheritdoc cref="LeaderScenario.Led"/>
    public static string Led(string army, string leader) => LeaderScenario.Led(army, leader);

    /// <inheritdoc cref="ArmyScenario.Place"/>
    public static string Place(string place, string? owner = null, int fortifications = 0) => ArmyScenario.Place(place, owner, fortifications);

    /// <inheritdoc cref="ArmyScenario.BattleSection"/>
    public static string BattleSection(double casualtyRate = 0.1, double noise = 0.2, double moraleLoss = 100, double breakThreshold = 0, double routThreshold = 0) =>
        ArmyScenario.BattleSection(casualtyRate, noise, moraleLoss, breakThreshold, routThreshold);

    /// <summary>
    /// <paramref name="army"/>, an <see cref="Army"/> with a goal to reach a place, striving to capture that place
    /// instead.
    /// </summary>
    public static string Capturing(string army) => Replace(army, "\"kind\": \"reachPlace\"", "\"kind\": \"capturePlace\"");

    /// <summary>The run's chronicle, each entry followed by the factions that know it, leaving out sightings.</summary>
    public static List<string> KnownWithoutSightings(Run run) =>
        [.. run.Chronicle.Entries.Where(e => !e.Text.Contains(" sight ", StringComparison.Ordinal)).Select(Known)];

    public static string Known(ChronicleEntry entry) => $"{entry.Text} [{string.Join(", ", entry.KnownTo)}]";

    private static string Replace(string json, string what, string with) =>
        json.Contains(what, StringComparison.Ordinal)
            ? json.Replace(what, with, StringComparison.Ordinal)
            : throw new InvalidOperationException($"The scenario has no '{what}' to replace.");
}
