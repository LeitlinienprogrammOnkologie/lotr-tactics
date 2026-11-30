namespace LotrTactics.Core.Items;

/// <summary>
/// On <paramref name="Tick"/>, <paramref name="Holder"/> claimed <paramref name="Item"/> (design §5): their will ran out,
/// and they will not give it up. Plain data, so a run's claims can be written out (ADR-0004).
/// </summary>
public sealed record ItemClaim(int Tick, string Item, string Holder);
