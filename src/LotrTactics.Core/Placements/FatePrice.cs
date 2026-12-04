using System.Globalization;
using LotrTactics.Core.Anchors;
using LotrTactics.Core.Numerics;

namespace LotrTactics.Core.Placements;

/// <summary>
/// What fate points do to an anchor, which the scenario chooses (ADR-0010): a <see cref="PercentagePrice"/>, as the slices
/// keep, or an <see cref="OddsPrice"/>, as a scenario of a whole war has. Each brings its own rules for placing, and
/// <see cref="FateAccount"/> keeps the rules both share, such as the budget's.
/// </summary>
public abstract record FatePrice
{
    private protected FatePrice()
    {
    }

    /// <summary>The fate points a placement of <paramref name="shift"/> costs, up or down.</summary>
    public abstract decimal CostOf(int shift);

    /// <summary><paramref name="shift"/> with its sign and its unit, such as "+20 percentage points".</summary>
    internal abstract string Describe(int shift);

    /// <summary>
    /// Why no placement of <paramref name="shift"/> can ever be made on <paramref name="anchor"/>, as a clause that follows
    /// the placement's description and a colon, or null if one can.
    /// </summary>
    internal abstract string? WhyNever(Anchor anchor, int shift);

    /// <summary>
    /// Why a placement of <paramref name="shift"/> cannot be made on an anchor where <paramref name="standing"/> stand, as
    /// the rest of a sentence about the placement, or null if it can, whatever the budget.
    /// </summary>
    internal abstract string? WhyNotBeside(IReadOnlyList<Placement> standing, int shift);

    /// <summary>
    /// The probability <paramref name="anchor"/> rolls at on <paramref name="tick"/>: its own, moved by
    /// <paramref name="standing"/>, the placements standing on it.
    /// </summary>
    internal abstract double ProbabilityOf(Anchor anchor, IReadOnlyList<Placement> standing, int tick);

    /// <summary>
    /// The probability <paramref name="anchor"/> would roll at once every one of <paramref name="standing"/>, the placements
    /// standing on it, had stood long enough to count as early, or null if the price has no such bonus there.
    /// </summary>
    internal abstract double? EarlyProbabilityOf(Anchor anchor, IReadOnlyList<Placement> standing);

    /// <summary>
    /// How many of the points of each of <paramref name="standing"/>, the placements standing on an anchor, are lost when they
    /// are withdrawn together on <paramref name="tick"/>, in the same order. The rest of them come back.
    /// </summary>
    internal abstract IReadOnlyList<decimal> LostByWithdrawing(IReadOnlyList<Placement> standing, int tick);
}

/// <summary>
/// A placement shifts any anchor's probability by percentage points, and costs <paramref name="CostPer10Points"/> fate
/// points for every 10 of them, up or down.
/// </summary>
public sealed record PercentagePrice(decimal CostPer10Points) : FatePrice
{
    /// <inheritdoc/>
    public override decimal CostOf(int shift) => Math.Abs(shift) * CostPer10Points / 10;

    /// <inheritdoc/>
    internal override string Describe(int shift) => $"{shift.ToString("+0;-0", CultureInfo.InvariantCulture)} percentage points";

    /// <inheritdoc/>
    internal override string? WhyNever(Anchor anchor, int shift) =>
        shift is 0 or < -100 or > 100 ? "a placement shifts an anchor by 1 to 100 percentage points, up or down." : null;

    /// <summary>Nothing: placements up and down stand together, and their shifts are summed.</summary>
    internal override string? WhyNotBeside(IReadOnlyList<Placement> standing, int shift) => null;

    /// <inheritdoc/>
    internal override double ProbabilityOf(Anchor anchor, IReadOnlyList<Placement> standing, int tick)
    {
        int shift = standing.Sum(p => p.Shift);
        if (shift == 0)
        {
            return anchor.Probability;
        }

        // In decimal, so that 0.85 and 10 percentage points make 0.95 and not 0.9499999999999999.
        return (double)Math.Clamp((decimal)anchor.Probability + (shift / 100m), 0m, 1m);
    }

    /// <summary>None: percentage points count the same whenever they were placed.</summary>
    internal override double? EarlyProbabilityOf(Anchor anchor, IReadOnlyList<Placement> standing) => null;

    /// <summary>None: a withdrawal refunds them in full, on any day.</summary>
    internal override IReadOnlyList<decimal> LostByWithdrawing(IReadOnlyList<Placement> standing, int tick) => new decimal[standing.Count];
}

/// <summary>
/// A placement is a whole number of fate points on a hinge, for or against, and each of them multiplies or divides the
/// hinge's odds, which are the chance that it fires against the chance that it doesn't (design §3, ADR-0010). Points for
/// and against never stand on one hinge together.
/// </summary>
/// <param name="PerPoint">What a point for a hinge multiplies its odds by, and a point against divides them by. More than 1.</param>
/// <param name="Limit">The most points that can stand on one hinge, for or against, before the early bonus. 1 or more.</param>
/// <param name="EarlyDays">The days a placement must have stood when its hinge rolls to count as early. 1 or more.</param>
/// <param name="EarlyFactor">How many times each point of an early placement counts. 1 or more, and 1 is no bonus.</param>
/// <param name="WithdrawalReturns">
/// The share of the points placed on an earlier day that a withdrawal returns, rounded down over all of them together. 0 to 1.
/// </param>
public sealed record OddsPrice(double PerPoint, int Limit, int EarlyDays, double EarlyFactor, decimal WithdrawalReturns) : FatePrice
{
    /// <inheritdoc/>
    public override decimal CostOf(int shift) => Math.Abs(shift);

    /// <inheritdoc/>
    internal override string Describe(int shift) =>
        $"{shift.ToString("+0;-0", CultureInfo.InvariantCulture)} {(shift is 1 or -1 ? "point" : "points")}";

    /// <inheritdoc/>
    internal override string? WhyNever(Anchor anchor, int shift) =>
        !anchor.Hinge ? $"'{anchor.Id}' is not a hinge, and this scenario's fate points go only on hinges."
        : shift == 0 || shift < -Limit || shift > Limit ? $"a placement is 1 to {Limit} points, for or against."
        : null;

    /// <inheritdoc/>
    internal override string? WhyNotBeside(IReadOnlyList<Placement> standing, int shift)
    {
        int there = standing.Sum(p => p.Shift);
        if (Math.Sign(there) == -Math.Sign(shift))
        {
            return $"cannot join the {there.ToString("+0;-0", CultureInfo.InvariantCulture)} standing there, " +
                "because points for and against never stand on one hinge together. Withdraw those first.";
        }

        return Math.Abs(shift) > Limit - Math.Abs(there)
            ? $"would make {(long)Math.Abs(there) + Math.Abs(shift)} points there, but at most {Limit} can stand on one hinge."
            : null;
    }

    /// <summary>Each placement counts as early if it has stood for <see cref="EarlyDays"/> by <paramref name="tick"/>.</summary>
    internal override double ProbabilityOf(Anchor anchor, IReadOnlyList<Placement> standing, int tick) =>
        Moved(anchor, standing, p => tick - p.Tick >= EarlyDays);

    /// <summary>Null for an anchor that isn't a hinge, since no points can stand there.</summary>
    internal override double? EarlyProbabilityOf(Anchor anchor, IReadOnlyList<Placement> standing) =>
        anchor.Hinge ? Moved(anchor, standing, _ => true) : null;

    /// <summary>
    /// None of those placed on <paramref name="tick"/> itself, and of all the others together what doesn't come back:
    /// <see cref="WithdrawalReturns"/> of them comes back, rounded down. Which of the others loses a point to the rounding is
    /// only bookkeeping: each, in order, loses what it adds to the loss of those before it.
    /// </summary>
    internal override IReadOnlyList<decimal> LostByWithdrawing(IReadOnlyList<Placement> standing, int tick)
    {
        var lost = new decimal[standing.Count];
        decimal older = 0;
        for (int i = 0; i < standing.Count; i++)
        {
            if (standing[i].Tick < tick)
            {
                decimal before = older;
                older += CostOf(standing[i].Shift);
                lost[i] = LostOf(older) - LostOf(before);
            }
        }

        return lost;
    }

    /// <summary>
    /// What a withdrawal loses of <paramref name="points"/> placed before its day, all taken back together. In decimal, so
    /// that a share such as 0.57 of 100 points returns 57 and not 56.99999999999999 rounded down.
    /// </summary>
    private decimal LostOf(decimal points) => points - Math.Floor(points * WithdrawalReturns);

    /// <summary>
    /// The probability whose odds are the hinge's own, multiplied by <see cref="PerPoint"/> to the power of the summed
    /// strengths of the placements, of which those count as early that <paramref name="early"/> says. The power is worked out
    /// with the core's own functions, so that native and WebAssembly runs roll at the same probability to the last bit
    /// (ADR-0004).
    /// </summary>
    private double Moved(Anchor anchor, IReadOnlyList<Placement> standing, Func<Placement, bool> early)
    {
        if (standing.Count == 0)
        {
            return anchor.Probability;
        }

        double strength = standing.Sum(p => StrengthOf(p, early(p)));
        double odds = anchor.Probability / (1 - anchor.Probability) * Maths.Exp(strength * Maths.Log(PerPoint));
        return double.IsPositiveInfinity(odds) ? 1 : odds / (1 + odds);
    }

    /// <summary>
    /// How much <paramref name="placement"/> counts on its hinge, in points: less than 0 against it. It's one product, its
    /// points times the early bonus if it's <paramref name="early"/>, so a weight of fate can join it as a factor (ADR-0008).
    /// </summary>
    private double StrengthOf(Placement placement, bool early) => placement.Shift * (early ? EarlyFactor : 1);
}
