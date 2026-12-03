namespace LotrTactics.Core.Items;

/// <summary>
/// On <paramref name="Tick"/>, <paramref name="Item"/> passed from the holder <paramref name="From"/> to
/// <paramref name="To"/>, who holds it now (design §5). Plain data, so a run's transfers can be written out (ADR-0004).
/// </summary>
public sealed record ItemTransfer(int Tick, string Item, string From, string To);

/// <summary>
/// On <paramref name="Tick"/>, <paramref name="Item"/> was destroyed while <paramref name="Holder"/> held it (design §4).
/// No one holds it from then on. Plain data (ADR-0004).
/// </summary>
public sealed record ItemDestruction(int Tick, string Item, string Holder);

/// <summary>
/// On <paramref name="Tick"/>, <paramref name="Item"/> came back to <paramref name="Maker"/>, who made it and holds it again
/// for the first time in the run (design §5). Plain data (ADR-0004).
/// </summary>
public sealed record ItemReturn(int Tick, string Item, string Maker);
