using LotrTactics.Core.Anchors;
using LotrTactics.Core.Characters;
using LotrTactics.Core.Factions;
using LotrTactics.Core.Items;

namespace LotrTactics.Core.Scenarios;

/// <summary>
/// What an anchor can ask about items (design §4, spec "Items"), among its "preconditions" (see ScenarioFile.Anchors.cs):
/// <code>
/// { "kind": "itemDestruction", "item": "item-id",
///   "destroyed": true }                          // or false: whether the item has been destroyed
/// { "kind": "heldBy", "item": "item-id",
///   "character": "character-id",                 // either this character
///   "side": "side-id" | "neutral",               // or any character on this side (the side they are on now), not both
///   "held": true }                               // or false: whether they hold it; no one holds a destroyed item
/// </code>
/// </summary>
public static partial class ScenarioFile
{
    private static ItemDestroyed ItemDestroyedOf(ItemDestructionData data, string where, List<Item> items) =>
        new(
            ItemIn(items, data.Item, $"{where}.item"),
            data.Destroyed ?? throw new FormatException($"{where}.destroyed is needed: true for destroyed, or false for not destroyed."));

    private static AnchorPrecondition HeldByOf(HeldByData data, string where, List<Character> characters, List<Item> items, Sides sides)
    {
        string item = ItemIn(items, data.Item, $"{where}.item");
        bool held = data.Held ?? throw new FormatException($"{where}.held is needed: true for held, or false for not held.");
        return (data.Character, data.Side) switch
        {
            ({ } character, null) => new ItemHeldBy(item, CharacterIn(characters, character, $"{where}.character"), held),
            (null, { } side) => new ItemHeldOnSide(item, SideNamed(sides, side, $"{where}.side"), held),
            (null, null) => throw new FormatException($"{where} must name a character or a side."),
            _ => throw new FormatException($"{where} names both a character and a side, but must name only one."),
        };
    }

    private sealed record ItemDestructionData(string Item, bool? Destroyed = null) : PreconditionData;

    private sealed record HeldByData(string Item, string? Character = null, string? Side = null, bool? Held = null) : PreconditionData;
}
