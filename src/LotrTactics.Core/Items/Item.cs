using LotrTactics.Core.Characters;
using LotrTactics.Core.Factions;

namespace LotrTactics.Core.Items;

/// <summary>
/// An object a character holds (design §5), whose effects come from scenario data (ADR-0005). The engine knows no item
/// by name: everything an item does is in <paramref name="Effects"/>.
/// </summary>
/// <param name="Holder">The id of the character who holds the item when a run starts.</param>
/// <param name="Effects">What the item does, in the order the scenario lists them.</param>
/// <param name="CorruptsTo">
/// The side a character the item corrupts switches to (spec "Corruption to a named side"): one the scenario declares,
/// which every item that <see cref="CanCorrupt"/> names. Null for an item that cannot corrupt and names none.
/// </param>
/// <param name="CorruptionPower">
/// How strongly the item corrupts, more than 0: of the items a character holds that can corrupt, the one with the greatest
/// names the side they switch to (<see cref="StrongestCorrupting"/>).
/// </param>
public sealed record Item(
    string Id, string Name, string Holder, IReadOnlyList<ItemEffect> Effects, Side? CorruptsTo = null, double CorruptionPower = Item.DefaultCorruptionPower)
{
    /// <summary>The corruption power of an item whose data gives none.</summary>
    public const double DefaultCorruptionPower = 1;

    /// <summary>
    /// The id of the character who made the item, or null if its data names none, as only an item that does something when it
    /// comes back to them needs to (<see cref="ReturnedToMaker"/>).
    /// </summary>
    public string? Maker { get; init; }

    /// <summary>
    /// Whether the item can corrupt its holder: it drains their will, is claimed, or drains their will further when worn.
    /// </summary>
    public bool CanCorrupt => Effects.Any(e => e is Drain or Claim or Worn { ExtraDrain: > 0 });

    /// <summary>
    /// Of <paramref name="held"/>, in the scenario's order, the item that can corrupt with the greatest corruption power,
    /// the first of those with as much, or null if none can corrupt. It names the side their holder is corrupted to,
    /// whichever of the items spent their will or is claimed (spec "Corruption to a named side").
    /// </summary>
    public static Item? StrongestCorrupting(IEnumerable<Item> held) => held.Where(i => i.CanCorrupt).MaxBy(i => i.CorruptionPower);
}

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
/// <paramref name="SignalTo"/>, which learns where they are and that they hold the item, wherever they are. The eyes of
/// that faction are not fooled: they see the wearer better, by <paramref name="SignalledBonus"/> (design §9).
/// </summary>
/// <param name="SignalledBonus">
/// The rating points the perception of a character in the faction <paramref name="SignalTo"/> gains against the wearer,
/// in place of the stealth bonus.
/// </param>
public sealed record Worn(double StealthBonus, double ExtraDrain, string SignalTo, double SignalledBonus = 0) : ItemEffect
{
    /// <summary>
    /// The rating points the wearer's stealth gains against the eyes of a character in <paramref name="faction"/> (null
    /// for none): the stealth bonus, but against the faction the signal goes to, less the signalled bonus.
    /// </summary>
    public double BonusAgainst(string? faction) =>
        string.Equals(faction, SignalTo, StringComparison.Ordinal) ? -SignalledBonus : StealthBonus;
}

/// <summary>
/// Characters near the item want to take it (design §5): those within <paramref name="Range"/> travel days of its holder
/// feel a pull to acquire it, the item's power, <paramref name="Strength"/>, against their will (<see cref="PullOn"/>).
/// </summary>
/// <param name="Strength">The pull on a character whose will is spent.</param>
/// <param name="Range">How far the pull reaches, in travel days from where the holder stands: 0 reaches only those there.</param>
public sealed record Lure(double Strength, decimal Range) : ItemEffect
{
    /// <summary>
    /// The pull on a character with <paramref name="will"/>: the strength, times the share of a full will they lack. A
    /// full will feels none, and a spent one the whole strength.
    /// </summary>
    public double PullOn(double will) => Strength * (Pools.Highest - will) / Pools.Highest;
}

/// <summary>
/// The item can be destroyed only at <paramref name="Place"/> (design §5, spec "Items"), while its holder is there, and not
/// even force lifts this. An item has at most one such effect.
/// </summary>
public sealed record RestrictedDestruction(string Place) : ItemEffect;

/// <summary>
/// When the item is destroyed, <paramref name="Characters"/>, who are bound to it, are killed, and each army of
/// <paramref name="Factions"/> loses <paramref name="MoraleLoss"/> morale (design §5, spec "Items"). No character or
/// faction is bound to an item twice.
/// </summary>
/// <param name="MoraleLoss">How much morale each of the factions' armies loses; 0 if no faction is bound.</param>
public sealed record Bound(IReadOnlyList<string> Characters, IReadOnlyList<string> Factions, double MoraleLoss) : ItemEffect;

/// <summary>
/// The first time the item's maker (<see cref="Item.Maker"/>) holds it again, every army of their faction gains
/// <paramref name="StrengthBy"/> strength and <paramref name="MoraleBy"/> morale (design §5, spec "Items"). And each day they
/// hold it, the hope of every character on a side hostile to theirs falls by <paramref name="HopeDrainPerDay"/>. Each is 0
/// if the item does nothing of the kind.
/// </summary>
public sealed record ReturnedToMaker(int StrengthBy, double MoraleBy, double HopeDrainPerDay) : ItemEffect;
