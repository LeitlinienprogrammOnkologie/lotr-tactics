using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Decisions;

namespace LotrTactics.Tests.Items;

/// <summary>
/// A <see cref="HuntScenario"/> in which the rider hunts the trinket instead of the walker. Unless the test says
/// otherwise, the walker holds it and the hunters start out believing so. If the test asks for one, the decoy, also of
/// the travellers, waits alone at a place as the company "decoys".
/// </summary>
internal static class ItemHuntScenario
{
    public const string HuntsTheWalker = "\"kind\": \"hunt\", \"character\": \"walker\",";

    public const string HuntsTheTrinket = "\"kind\": \"hunt\", \"item\": \"trinket\",";

    /// <param name="hunt">The hunt scenario, from <see cref="HuntScenario.Json"/>.</param>
    /// <param name="holder">Who holds the trinket.</param>
    /// <param name="believedHolder">Who the hunters start out believing holds it, or null for no belief.</param>
    public static string Json(string hunt, string holder = "walker", string? believedHolder = "walker", string? decoyAt = null)
    {
        string json = ItemScenario.WithItems(ItemScenario.Replace(hunt, HuntsTheWalker, HuntsTheTrinket), ItemScenario.Item("trinket", holder));
        if (decoyAt is not null)
        {
            json = ItemScenario.Replace(json, "\"members\": [\"walker\"] }", "\"members\": [\"walker\", \"decoy\"] }");
            json = ItemScenario.Replace(json, "\"characters\": [", "\"characters\": [ { \"id\": \"decoy\", \"name\": \"The decoy\" },");
            json = ItemScenario.Replace(
                json, "\"companies\": [", $$"""
                "companies": [ { "id": "decoys", "name": "The decoys", "members": ["decoy"], "at": "{{decoyAt}}" },
                """);
        }

        return believedHolder is null ? json : HolderBeliefTests.WithHolderBelief(json, HuntScenario.Hunters, "trinket", believedHolder);
    }

    public static Scenario Load(string json) => HuntScenario.Load(json);
}
