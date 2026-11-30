using System.Globalization;

namespace LotrTactics.Tests.Items;

/// <summary>
/// Adds items with the lure effect (design §5) to a test scenario such as an <see cref="Encounters.EncounterScenario"/>,
/// together with the templates such a scenario needs.
/// </summary>
internal static class LureScenario
{
    public const string Template = "\"lureAttempt\": \"{date}: {character} tries to take {item} from {holder}.\",";

    /// <summary>The lure effect: characters within <paramref name="range"/> travel days feel a pull of <paramref name="strength"/>.</summary>
    public static string Lure(double strength, double range = 0) =>
        string.Create(CultureInfo.InvariantCulture, $$"""{ "kind": "lure", "strength": {{strength}}, "range": {{range}} }""");

    /// <summary>
    /// Adds an "items" list holding <paramref name="items"/>, made with <see cref="WillScenario.Item"/>, with the templates
    /// for items, will failing, claims and attempts to take an item.
    /// </summary>
    public static string WithItems(string json, params string[] items) =>
        ItemScenario.Replace(WillScenario.WithItems(json, items), "\"templates\": {", "\"templates\": {\n    " + Template);

    /// <summary>
    /// Gives <paramref name="character"/>, who has no "goals" list and whose name is "The" followed by their id as in an
    /// <see cref="Encounters.EncounterScenario"/>, the one goal <paramref name="goal"/>.
    /// </summary>
    public static string WithGoal(string json, string character, string goal)
    {
        string start = $$"""{ "id": "{{character}}", "name": "The {{character}}" """.TrimEnd();
        return ItemScenario.Replace(json, start, $$"""{{start}}, "goals": [ {{goal}} ]""");
    }
}
