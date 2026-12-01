using System.Globalization;

namespace LotrTactics.Tests.Armies;

/// <summary>
/// Armies and goals for <see cref="ArmyScenario.Json"/> whose goals go beyond reaching a place: holding, capturing and
/// protecting a place (design §7, spec "Goals").
/// </summary>
internal static class GoalArmy
{
    /// <summary>
    /// An army of <paramref name="faction"/> at <paramref name="at"/>, named after its id as <see cref="ArmyScenario.Army"/>
    /// names it, at full morale and a march pace of 1, striving for <paramref name="goals"/> (see <see cref="Goal"/>).
    /// </summary>
    public static string Army(string id, string faction, string at, int strength, params string[] goals) =>
        $$"""
        {
          "id": "{{id}}", "name": "The {{id}}", "faction": "{{faction}}", "strength": {{strength}},
          "at": "{{at}}",
          "goals": [{{string.Join(", ", goals)}}]
        }
        """;

    /// <summary>A goal of <paramref name="kind"/> ("holdPlace", "capturePlace", "protectPlace" or "reachPlace") on <paramref name="place"/>.</summary>
    public static string Goal(string kind, string place, double weight = 1) =>
        string.Create(CultureInfo.InvariantCulture, $$"""{ "kind": "{{kind}}", "place": "{{place}}", "weight": {{weight}} }""");
}
