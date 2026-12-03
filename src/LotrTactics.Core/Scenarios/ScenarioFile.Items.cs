using System.Globalization;
using System.Text.Json.Serialization;
using LotrTactics.Core.Characters;
using LotrTactics.Core.Chronicles;
using LotrTactics.Core.Decisions;
using LotrTactics.Core.Factions;
using LotrTactics.Core.Items;
using LotrTactics.Core.Maps;

namespace LotrTactics.Core.Scenarios;

/// <summary>
/// The scenario's items (design §5), optional. Each one's shape:
/// <code>
/// "items": [ {
///   "id": "...",
///   "name": "...",
///   "holder": "character-id",     // who holds it when the run starts
///   "maker": "character-id",      // optional: who made it; see ScenarioFile.Makers.cs
///   "corruptsTo": "side-id",      // the side a character it corrupts switches to: needed if it can corrupt (it
///                                 // drains, is claimed, or drains more when worn), and one of the scenario's sides
///   "corruptionPower": 1,         // optional, more than 0, only if it can corrupt: of the items a character holds that can
///                                 // corrupt, the one with the greatest decides the side, the first in this list if equal
///   "effects": [                  // optional: what it does, each { "kind": "...", ... }
///     { "kind": "drain", "perDay": 0.5 },     // the holder's will falls by this much each day; more than 0
///     { "kind": "claim", "willAtMost": 0 },   // a holder whose will falls to this or below claims it; 0 to 100
///     { "kind": "worn", ... },               // the holder can wear it: see ScenarioFile.Worn.cs
///     { "kind": "lure", ... },                // those near it want to take it; see ScenarioFile.Lures.cs
///     { "kind": "restrictedDestruction",      // it can be destroyed only at this place, while its holder is there; at
///       "place": "place-id" },                // most one for an item
///     { "kind": "bound", ... },               // those its destruction brings down: see ScenarioFile.Bound.cs
///     { "kind": "returnedToMaker", ... }      // what its maker holding it again brings: see ScenarioFile.Makers.cs
///   ]
/// } ]
/// </code>
/// A drain or a claim needs the templates for a will failing and a claim (see ScenarioFile.Pools.cs).
/// A scenario with items needs the template for an item changing hands:
/// <code>
/// "templates": { "itemTaken": "{date}: {holder} ... {item} ... {character}." }   // the new holder, the item, the one it was taken from
/// </code>
/// An end condition can end the run once an item is held by a character on a side (the side they are on now):
/// <code>
/// { "kind": "heldBy", "id": "...", "item": "item-id", "side": "side-id" | "neutral", "template": "{date}: {holder} ... {item} ..." }
/// </code>
/// A faction always knows what its own members hold. It can also start out believing, rightly or wrongly, who holds
/// another item:
/// <code>
/// "factions": [ { "id": "...", ..., "beliefs": { "holders": [ { "item": "item-id", "holder": "character-id" } ] } } ]
/// </code>
/// </summary>
public static partial class ScenarioFile
{
    private static ScenarioList<Item> Items(ScenarioList<ItemData> data, List<Character> characters, Map map, Sides sides)
    {
        var items = new List<Item>();
        var seen = new SeenIds();
        for (int i = 0; i < data.Count; i++)
        {
            string where = data.WhereIs(i);
            var item = data[i];
            seen.Add(item.Id, where);

            var effects = (item.Effects ?? []).Select((e, n) => ItemEffect(e, $"{where}.effects[{n}]", characters, map)).ToList();
            CheckOnePlaceOfDestruction(effects, where);
            var read = new Item(item.Id, item.Name, CharacterIn(characters, item.Holder, $"{where}.holder"), effects)
            {
                Maker = MakerOf(item, effects, where, characters),
            };
            items.Add(read with
            {
                CorruptsTo = item.CorruptsTo is { } side ? DeclaredSideNamed(sides, side, $"{where}.corruptsTo")
                    : read.CanCorrupt ? throw new FormatException(
                        $"{where}.corruptsTo is needed, because the item can corrupt: name the side a character it corrupts switches to.")
                    : null,
                CorruptionPower = item.CorruptionPower switch
                {
                    null => Item.DefaultCorruptionPower,
                    _ when !read.CanCorrupt => throw new FormatException($"{where}.corruptionPower is only for an item that can corrupt."),
                    > 0 => item.CorruptionPower.Value,
                    _ => throw new FormatException(string.Create(
                        CultureInfo.InvariantCulture, $"{where}.corruptionPower must be more than 0, but is {item.CorruptionPower}.")),
                },
            });
        }

        return data.As(items);
    }

    /// <summary>Checks that <paramref name="effects"/>, of the item at <paramref name="where"/>, restrict its destruction to one place at most.</summary>
    private static void CheckOnePlaceOfDestruction(List<ItemEffect> effects, string where)
    {
        int first = effects.FindIndex(e => e is RestrictedDestruction);
        int second = effects.FindIndex(first + 1, e => e is RestrictedDestruction);
        if (second >= 0)
        {
            throw new FormatException($"{where}.effects[{second}] is a second restrictedDestruction, but an item can be destroyed at only one place.");
        }
    }

    /// <summary>Gives each faction the holders its data says it believes in when a run starts.</summary>
    private static ScenarioList<Faction> WithBelievedHolders(ScenarioList<Faction> factions, IReadOnlyList<FactionData> data, List<Item> items, List<Character> characters)
    {
        for (int i = 0; i < data.Count; i++)
        {
            string where = $"{factions.WhereIs(i)}.beliefs.holders";
            var holders = new List<ItemHolding>();
            var beliefs = data[i].Beliefs?.Holders ?? [];
            for (int n = 0; n < beliefs.Count; n++)
            {
                var belief = beliefs[n];
                if (!items.Exists(item => string.Equals(item.Id, belief.Item, StringComparison.Ordinal)))
                {
                    throw new FormatException($"{where}[{n}].item names '{belief.Item}', which is not one of the scenario's items.");
                }

                if (holders.Exists(h => string.Equals(h.Item, belief.Item, StringComparison.Ordinal)))
                {
                    throw new FormatException($"{where}[{n}].item names '{belief.Item}', which the faction already believes someone holds.");
                }

                holders.Add(new ItemHolding(belief.Item, CharacterIn(characters, belief.Holder, $"{where}[{n}].holder")));
            }

            factions[i] = factions[i] with { BelievedHolders = holders };
        }

        return factions;
    }

    private static HeldByEndCondition HeldBy(HeldByEndConditionData data, string where, List<Item> items, Sides sides) =>
        new(
            data.Id,
            items.Exists(i => string.Equals(i.Id, data.Item, StringComparison.Ordinal))
                ? data.Item
                : throw new FormatException($"{where}.item names '{data.Item}', which is not one of the scenario's items."),
            SideNamed(sides, data.Side, $"{where}.side"),
            At($"{where}.template", () => ChronicleTemplate.Parse(data.Template, ChronicleSlots.Date, ChronicleSlots.Holder, ChronicleSlots.Item).As("ending")));

    private static ScenarioTemplates WithItemTemplates(ScenarioTemplates templates, TemplatesData data, bool hasItems) =>
        templates with
        {
            ItemTaken = data.ItemTaken is { } text
                ? At("templates.itemTaken", () => ChronicleTemplate.Parse(
                    text, ChronicleSlots.Date, ChronicleSlots.Holder, ChronicleSlots.Item, ChronicleSlots.Character).As("itemTaken"))
                : hasItems ? throw new FormatException("templates.itemTaken is needed, because the scenario has items.")
                : null,
        };

    /// <summary>Checks that every item a character's hunt goal names is one of the scenario's items.</summary>
    private static void CheckHuntedItems(ScenarioList<Character> characters, List<Item> items)
    {
        for (int i = 0; i < characters.Count; i++)
        {
            for (int g = 0; g < characters[i].Goals.Count; g++)
            {
                if (characters[i].Goals[g] is HuntItemGoal hunt && !items.Exists(item => string.Equals(item.Id, hunt.Item, StringComparison.Ordinal)))
                {
                    throw new FormatException($"{characters.WhereIs(i)}.goals[{g}].item names '{hunt.Item}', which is not one of the scenario's items.");
                }
            }
        }
    }

    /// <summary>Every effect of <paramref name="items"/> of the kind <typeparamref name="T"/>, in order, with where it is written, such as "items[2].effects[0]".</summary>
    private static IEnumerable<(T Effect, string Where)> EffectsOf<T>(ScenarioList<Item> items)
        where T : ItemEffect =>
        Enumerable.Range(0, items.Count).SelectMany(i => EffectsOf<T>(items, i));

    /// <summary>Those of the item at <paramref name="index"/> alone.</summary>
    private static IEnumerable<(T Effect, string Where)> EffectsOf<T>(ScenarioList<Item> items, int index)
        where T : ItemEffect =>
        items[index].Effects
            .Select((effect, n) => (Effect: effect, Where: $"{items.WhereIs(index)}.effects[{n}]"))
            .Where(e => e.Effect is T)
            .Select(e => ((T)e.Effect, e.Where));

    private static ItemEffect ItemEffect(ItemEffectData data, string where, List<Character> characters, Map map) =>
        data switch
        {
            DrainData drain => drain.PerDay > 0
                ? new Drain(drain.PerDay)
                : throw new FormatException($"{where}.perDay must be more than 0, but is {drain.PerDay}."),
            ClaimData claim => claim.WillAtMost is >= Pools.Lowest and <= Pools.Highest
                ? new Claim(claim.WillAtMost)
                : throw new FormatException($"{where}.willAtMost must be from {Pools.Lowest} to {Pools.Highest}, but is {claim.WillAtMost}."),
            WornData worn => ToWorn(worn, where),
            LureData lure => ToLure(lure, where),
            RestrictedDestructionData restricted => new RestrictedDestruction(PlaceOn(map, restricted.Place, $"{where}.place")),
            BoundData bound => ToBound(bound, where, characters),
            ReturnedToMakerData returned => ToReturnedToMaker(returned, where),
            _ => throw new FormatException($"{where} has a kind this version cannot read."),
        };

    private sealed record ItemData(
        string Id,
        string Name,
        string Holder,
        IReadOnlyList<ItemEffectData>? Effects = null,
        string? CorruptsTo = null,
        double? CorruptionPower = null,
        string? Maker = null);

    private sealed record HeldByEndConditionData(string Id, string Item, string Side, string Template) : EndConditionData(Id, Template);

    private sealed record FactionBeliefsData(IReadOnlyList<ItemHoldingData>? Holders = null);

    private sealed record ItemHoldingData(string Item, string Holder);

    /// <summary>An item effect. Each kind derives from this record, with a <c>[JsonDerivedType]</c> naming its "kind".</summary>
    [JsonPolymorphic(TypeDiscriminatorPropertyName = "kind")]
    [JsonDerivedType(typeof(DrainData), "drain")]
    [JsonDerivedType(typeof(ClaimData), "claim")]
    [JsonDerivedType(typeof(WornData), "worn")]
    [JsonDerivedType(typeof(LureData), "lure")]
    [JsonDerivedType(typeof(RestrictedDestructionData), "restrictedDestruction")]
    [JsonDerivedType(typeof(BoundData), "bound")]
    [JsonDerivedType(typeof(ReturnedToMakerData), "returnedToMaker")]
    private abstract record ItemEffectData;

    private sealed record DrainData(double PerDay) : ItemEffectData;

    private sealed record ClaimData(double WillAtMost) : ItemEffectData;

    private sealed record RestrictedDestructionData(string Place) : ItemEffectData;
}
