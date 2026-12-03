namespace LotrTactics.Tests.Scenarios;

/// <summary>
/// Three sides for tests of a war among many sides (spec "What reads hostility"): the realm and the allies, who are not
/// hostile to each other, and the horde, hostile to both. <see cref="Armies"/> turns an army scenario
/// (<see cref="LotrTactics.Tests.Armies.ArmyScenario"/>, <see cref="LotrTactics.Tests.Armies.LeaderScenario.JsonWithPeople"/>) into a war among them: the
/// West stands for the realm, the East for the horde, and a fourth faction, the South, for the allies. The hillfolk stay
/// neutral.
/// </summary>
internal static class ThreeSides
{
    /// <summary>The <c>"sides"</c> and <c>"hostility"</c> of the three, each followed by a comma, as <see cref="TestScenario.Sides"/>.</summary>
    public const string Json =
        """
        "sides": [
            { "id": "realm", "name": "the realm" },
            { "id": "ally", "name": "the allies" },
            { "id": "horde", "name": "the horde" }
          ],
          "hostility": [ ["realm", "horde"], ["ally", "horde"] ],
        """;

    /// <summary>
    /// <paramref name="json"/>, an army scenario on good and evil, as a war among the three sides: the West on the realm's
    /// side, the East on the horde's, and the South, a faction of <paramref name="southMembers"/> listed before the
    /// hillfolk, on the allies'. The battle's end tells each side's losses.
    /// </summary>
    public static string Armies(string json, params string[] southMembers)
    {
        json = TestScenario.Replace(json, TestScenario.Sides, Json);
        json = TestScenario.Replace(
            json,
            "the good side lost {losses:good} and the evil side {losses:evil}.",
            "the realm lost {losses:realm}, the allies {losses:ally} and the horde {losses:horde}.");
        json = TestScenario.Replace(json, "\"disposition\": 100 }", Leaning("realm") + " }");
        json = TestScenario.Replace(json, "\"disposition\": -100 }", Leaning("horde") + " }");
        json = TestScenario.Replace(json, ", \"disposition\": 0 }", " }");
        string south = string.Join(", ", southMembers.Select(m => $"\"{m}\""));
        return TestScenario.Replace(
            json,
            "{ \"id\": \"hillfolk\"",
            $"{{ \"id\": \"south\", \"name\": \"The South\", \"members\": [{south}], {Leaning("ally")} }}, {{ \"id\": \"hillfolk\"");
    }

    /// <summary>A faction's or factionless character's dispositions, putting them on <paramref name="side"/> and no other.</summary>
    public static string Leaning(string side) => $"\"dispositions\": {{ \"{side}\": 100 }}";

    /// <summary>
    /// <paramref name="json"/> with the templates for two sides becoming hostile and making peace (spec "Sides and
    /// hostility"), which a scenario whose anchors change hostility needs: "{date}: {side} and {otherSide} fall out." and
    /// "{date}: {side} and {otherSide} make peace.".
    /// </summary>
    public static string WithHostilityTemplates(string json) =>
        TestScenario.Replace(
            json,
            "\"templates\": {",
            """
            "templates": {
                "becomeHostile": "{date}: {side} and {otherSide} fall out.",
                "makePeace": "{date}: {side} and {otherSide} make peace.",
            """);

    /// <summary>An effect making <paramref name="side"/> and <paramref name="other"/> hostile, or ending their hostility.</summary>
    public static string SetHostility(string side, string other, bool hostile) =>
        $$"""{ "kind": "setHostility", "sides": ["{{side}}", "{{other}}"], "hostile": {{(hostile ? "true" : "false")}} }""";

    /// <summary>A precondition that <paramref name="side"/> and <paramref name="other"/> are, or are not, hostile.</summary>
    public static string Hostility(string side, string other, bool hostile) =>
        $$"""{ "kind": "hostility", "sides": ["{{side}}", "{{other}}"], "hostile": {{(hostile ? "true" : "false")}} }""";
}
