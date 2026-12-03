namespace LotrTactics.Core.Placements;

/// <summary>
/// What fate points do to an anchor, which the scenario chooses (ADR-0010): a <see cref="PercentagePrice"/>, as the slices
/// keep, or an <see cref="OddsPrice"/>, as a scenario of a whole war has. Each brings its own rules for placing.
/// </summary>
public abstract record FatePrice
{
    private protected FatePrice()
    {
    }

    /// <summary>The fate points a placement of <paramref name="shift"/> costs, up or down.</summary>
    public abstract decimal CostOf(int shift);
}

/// <summary>
/// A placement shifts any anchor's probability by percentage points, and costs <paramref name="CostPer10Points"/> fate
/// points for every 10 of them, up or down.
/// </summary>
public sealed record PercentagePrice(decimal CostPer10Points) : FatePrice
{
    /// <inheritdoc/>
    public override decimal CostOf(int shift) => Math.Abs(shift) * CostPer10Points / 10;
}

/// <summary>
/// A placement is a whole number of fate points on a hinge, for or against, and each of them multiplies or divides the
/// hinge's odds, which are the chance that it fires against the chance that it doesn't (design §3, ADR-0010).
/// </summary>
/// <param name="PerPoint">What a point for a hinge multiplies its odds by, and a point against divides them by. More than 1.</param>
/// <param name="Limit">The most points that can stand on one hinge, for or against, before the early bonus. 1 or more.</param>
/// <param name="EarlyDays">The days a placement must have stood when its hinge rolls to count as early. 1 or more.</param>
/// <param name="EarlyFactor">How many times each point of an early placement counts. 1 or more, and 1 is no bonus.</param>
public sealed record OddsPrice(double PerPoint, int Limit, int EarlyDays, double EarlyFactor) : FatePrice
{
    /// <inheritdoc/>
    public override decimal CostOf(int shift) => Math.Abs(shift);
}
