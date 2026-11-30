namespace LotrTactics.Core.Items;

/// <summary>
/// An object a character holds (design §5), whose effects come from scenario data (ADR-0005). The engine knows no item
/// by name: everything an item does is in <paramref name="Effects"/>.
/// </summary>
/// <param name="Holder">The id of the character who holds the item when a run starts.</param>
/// <param name="Effects">What the item does, in the order the scenario lists them.</param>
public sealed record Item(string Id, string Name, string Holder, IReadOnlyList<ItemEffect> Effects);

/// <summary><paramref name="Item"/>, held by the character <paramref name="Holder"/>.</summary>
public sealed record ItemHolding(string Item, string Holder);

/// <summary>
/// One of an item's effects, from the fixed set of design §5: drain, worn, lure, restricted destruction, claim, bound
/// and returned to maker. Each kind is a record deriving from this one, read from the item's "effects" list.
/// </summary>
public abstract record ItemEffect;

/// <summary>Each day, the will of the item's holder falls by <paramref name="PerDay"/>, unless they are killed.</summary>
public sealed record Drain(double PerDay) : ItemEffect;

/// <summary>
/// A holder whose will falls to <paramref name="WillAtMost"/> or below claims the item: their will fails, so they
/// become corrupted and switch side, and from then on they will not hand it over (design §5).
/// </summary>
public sealed record Claim(double WillAtMost) : ItemEffect;

/// <summary>
/// The holder can wear the item (design §5). While they do, their stealth is <paramref name="StealthBonus"/> rating points
/// higher, their will falls by <paramref name="ExtraDrain"/> more that day, and each use sends a signal to the faction
/// <paramref name="SignalTo"/>, which learns where they are and that they hold the item, wherever they are.
/// </summary>
public sealed record Worn(double StealthBonus, double ExtraDrain, string SignalTo) : ItemEffect;
