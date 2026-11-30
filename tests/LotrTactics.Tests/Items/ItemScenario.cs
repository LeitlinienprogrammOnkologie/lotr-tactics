namespace LotrTactics.Tests.Items;

/// <summary>
/// Adds items (design §5) to a test scenario such as an <see cref="Encounters.EncounterScenario"/>: an "items" list, and
/// the "itemTaken" template a scenario with items needs.
/// </summary>
internal static class ItemScenario
{
    public const string ItemTakenTemplate = "\"itemTaken\": \"{date}: {holder} takes {item} from {character}.\",";

    /// <summary>An item with no effects, its name "the" followed by its id.</summary>
    public static string Item(string id, string holder) =>
        $$"""{ "id": "{{id}}", "name": "the {{id}}", "holder": "{{holder}}" }""";

    /// <summary>Adds an "items" list holding <paramref name="items"/>, and the "itemTaken" template.</summary>
    public static string WithItems(string json, params string[] items) =>
        Replace(
            Replace(json, "\"templates\": {", "\"templates\": {\n    " + ItemTakenTemplate),
            "\"endConditions\": [",
            $"\"items\": [ {string.Join(", ", items)} ],\n  \"endConditions\": [");

    /// <summary>Replaces the one place <paramref name="old"/> appears, failing if it is not there.</summary>
    public static string Replace(string json, string old, string replacement)
    {
        int at = json.IndexOf(old, StringComparison.Ordinal);
        if (at < 0)
        {
            throw new ArgumentException($"The scenario has no '{old}' to replace.", nameof(old));
        }

        return string.Concat(json.AsSpan(0, at), replacement, json.AsSpan(at + old.Length));
    }
}
