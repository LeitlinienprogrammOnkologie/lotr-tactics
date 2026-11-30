namespace LotrTactics.Core.Items;

/// <summary>
/// On <paramref name="Tick"/>, <paramref name="Holder"/> put on <paramref name="Item"/>, an item they can wear (design §5),
/// and wore it for the rest of that day. Each such use sends the item's signal. Plain data, so a run's uses can be
/// written out (ADR-0004).
/// </summary>
public sealed record ItemWorn(int Tick, string Item, string Holder);
