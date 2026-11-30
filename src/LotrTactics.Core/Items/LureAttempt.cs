namespace LotrTactics.Core.Items;

/// <summary>
/// On <paramref name="Tick"/>, <paramref name="Character"/>, in the grip of the lure of <paramref name="Item"/>, tried to
/// take it from <paramref name="Holder"/>, a companion (design §5), and <paramref name="Took"/> says whether they did.
/// </summary>
public sealed record LureAttempt(int Tick, string Item, string Character, string Holder, bool Took);
