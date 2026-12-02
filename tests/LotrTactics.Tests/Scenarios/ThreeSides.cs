using LotrTactics.Core.Scenarios;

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
    /// Whether a scenario may declare more than two sides yet. Ticket 02 held every scenario to two sides hostile to each
    /// other until a faction could hold a disposition toward each side (ticket 03); until then, a test of three sides is
    /// skipped.
    /// </summary>
    public static string? NotYet { get; } = Probe();

    private static string? Probe()
    {
        try
        {
            _ = TestScenario.Load(TestScenario.Replace(TestScenario.Json("23 September 3018", "30 September 3018"), TestScenario.Sides, Json));
            return null;
        }
        catch (ScenarioException e) when (e.ToString().Contains("for now", StringComparison.Ordinal))
        {
            return "A scenario can't declare three sides until each faction holds a disposition toward each side (ticket 03).";
        }
    }
}

/// <summary>A fact about three sides: skipped while a scenario can't declare them (<see cref="ThreeSides.NotYet"/>).</summary>
public sealed class FactWithThreeSidesAttribute : FactAttribute
{
    public FactWithThreeSidesAttribute()
    {
        if (ThreeSides.NotYet is { } reason)
        {
            Skip = reason;
        }
    }
}

/// <summary>A theory about three sides: skipped while a scenario can't declare them (<see cref="ThreeSides.NotYet"/>).</summary>
public sealed class TheoryWithThreeSidesAttribute : TheoryAttribute
{
    public TheoryWithThreeSidesAttribute()
    {
        if (ThreeSides.NotYet is { } reason)
        {
            Skip = reason;
        }
    }
}
