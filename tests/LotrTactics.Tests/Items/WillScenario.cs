using System.Globalization;

namespace LotrTactics.Tests.Items;

/// <summary>
/// Adds items whose effects work on will (design §5), drain and claim, to a test scenario such as an
/// <see cref="Encounters.EncounterScenario"/>, together with the templates such a scenario needs, and sets the pools
/// its characters start with.
/// </summary>
internal static class WillScenario
{
    public const string Templates =
        "\"corrupted\": \"{date}: the will of {character} fails.\", \"claim\": \"{date}: {holder} claims {item} and will not give it up.\",";

    /// <summary>The drain effect: the holder's will falls by <paramref name="perDay"/> each day.</summary>
    public static string Drain(double perDay) =>
        string.Create(CultureInfo.InvariantCulture, $$"""{ "kind": "drain", "perDay": {{perDay}} }""");

    /// <summary>The claim effect: a holder whose will falls to <paramref name="willAtMost"/> or below claims the item.</summary>
    public static string Claim(double willAtMost = 0) =>
        string.Create(CultureInfo.InvariantCulture, $$"""{ "kind": "claim", "willAtMost": {{willAtMost}} }""");

    /// <summary>
    /// An item with <paramref name="effects"/>, its name "the" followed by its id, which corrupts to the evil side if it
    /// can corrupt (<see cref="ItemCorruptingTo"/>).
    /// </summary>
    public static string Item(string id, string holder, params string[] effects) => ItemCorruptingTo("evil", id, holder, effects);

    /// <summary>
    /// An item with <paramref name="effects"/>, its name "the" followed by its id, that corrupts to the side with the id
    /// <paramref name="side"/> (<c>"corruptsTo"</c>).
    /// </summary>
    public static string ItemCorruptingTo(string side, string id, string holder, params string[] effects) =>
        $$"""{ "id": "{{id}}", "name": "the {{id}}", "holder": "{{holder}}", "corruptsTo": "{{side}}", "effects": [ {{string.Join(", ", effects)}} ] }""";

    /// <summary><paramref name="item"/> (an <see cref="ItemCorruptingTo"/>) with the corruption power <paramref name="power"/>, a JSON number.</summary>
    public static string WithCorruptionPower(string item, string power) =>
        ItemScenario.Replace(item, "\"effects\":", $"\"corruptionPower\": {power}, \"effects\":");

    /// <summary>Adds an "items" list holding <paramref name="items"/>, with the templates for items, will failing and claims.</summary>
    public static string WithItems(string json, params string[] items) =>
        ItemScenario.Replace(ItemScenario.WithItems(json, items), "\"templates\": {", "\"templates\": {\n    " + Templates);

    /// <summary>
    /// Gives <paramref name="character"/>, whose name is "The" followed by their id as in an
    /// <see cref="Encounters.EncounterScenario"/>, the pools they start with, such as <c>"will": 10</c>.
    /// </summary>
    public static string WithPools(string json, string character, string pools)
    {
        string start = $$"""{ "id": "{{character}}", "name": "The {{character}}" """.TrimEnd();
        return ItemScenario.Replace(json, start, $$"""{{start}}, "pools": { {{pools}} }""");
    }
}
