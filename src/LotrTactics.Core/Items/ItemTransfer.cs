namespace LotrTactics.Core.Items;

/// <summary>
/// On <paramref name="Tick"/>, <paramref name="Item"/> passed from the holder <paramref name="From"/> to
/// <paramref name="To"/>, who holds it now (design §5). Plain data, so a run's transfers can be written out (ADR-0004).
/// </summary>
public sealed record ItemTransfer(int Tick, string Item, string From, string To);
