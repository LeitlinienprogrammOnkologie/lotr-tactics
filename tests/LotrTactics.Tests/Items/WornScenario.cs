using System.Globalization;

namespace LotrTactics.Tests.Items;

/// <summary>
/// Adds items with the worn effect (design §5) to a test scenario such as an <see cref="Encounters.EncounterScenario"/>,
/// together with the templates such a scenario needs, and a third faction, the watchers, on the evil side with no one
/// anywhere near, for a signal to go to.
/// </summary>
internal static class WornScenario
{
    public const string Template = "\"worn\": \"{date}: {holder} puts on {item}.\",";

    public const string Watchers = "watchers";

    /// <summary>
    /// The worn effect: while the holder wears the item, their stealth is <paramref name="stealthBonus"/> higher, their
    /// will falls by <paramref name="extraDrain"/> more that day, and the faction <paramref name="signalTo"/> learns where they are.
    /// That faction's eyes see the wearer <paramref name="signalledBonus"/> better, and the effect leaves it out if null.
    /// </summary>
    public static string Worn(double stealthBonus, double extraDrain, string signalTo, double? signalledBonus = null) =>
        string.Create(
            CultureInfo.InvariantCulture,
            $$"""{ "kind": "worn", "stealthBonus": {{stealthBonus}}, "extraDrain": {{extraDrain}}, "signalTo": "{{signalTo}}"{{(signalledBonus is { } b ? $", \"signalledBonus\": {b.ToString(CultureInfo.InvariantCulture)}" : "")}} }""");

    /// <summary>
    /// Adds an "items" list holding <paramref name="items"/>, with the templates for items, will failing, claims and
    /// putting an item on, and the watchers after the hunters in the scenario's faction order.
    /// </summary>
    public static string WithItems(string json, params string[] items) =>
        ItemScenario.Replace(
            ItemScenario.Replace(WillScenario.WithItems(json, items), "\"templates\": {", "\"templates\": {\n    " + Template),
            "\"members\": [\"rider\"] }",
            $$"""
            "members": ["rider"] },
                { "id": "{{Watchers}}", "name": "The watchers", "disposition": -100, "members": [] }
            """);
}
