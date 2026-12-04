namespace LotrTactics.Core.Placements;

/// <summary>
/// Something Fate does in a run, on <paramref name="Tick"/>, to the anchor <paramref name="Anchor"/> (design §3). Fate's
/// inputs are part of what a run is a pure function of (ADR-0004), so they are plain, timestamped data.
/// </summary>
/// <param name="Tick">The tick it is made on. It takes effect from the start of that tick, before the day is simulated.</param>
public abstract record FateInput(string Anchor, int Tick);

/// <summary>
/// Fate points put on <paramref name="Anchor"/> to make it more or less likely. It applies if and when the anchor rolls, as
/// long as it was made before then.
/// </summary>
/// <param name="Shift">
/// How far, up (positive) or down (negative): in percentage points with a <see cref="PercentagePrice"/>, and in whole fate
/// points for or against a hinge with an <see cref="OddsPrice"/>.
/// </param>
public sealed record Placement(string Anchor, int Shift, int Tick) : FateInput(Anchor, Tick);

/// <summary>
/// Takes back every placement standing on <paramref name="Anchor"/>. If the anchor has not rolled yet, their points are
/// refunded: all of them with a <see cref="PercentagePrice"/>, and with an <see cref="OddsPrice"/> those placed that day and
/// its <see cref="OddsPrice.WithdrawalReturns"/> of the rest, rounded down over all of the rest together. If it has rolled,
/// they were spent on the roll and the withdrawal changes nothing.
/// </summary>
public sealed record Withdrawal(string Anchor, int Tick) : FateInput(Anchor, Tick);
