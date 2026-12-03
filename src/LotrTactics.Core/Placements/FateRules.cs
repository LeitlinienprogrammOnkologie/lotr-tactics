namespace LotrTactics.Core.Placements;

/// <summary>
/// What the scenario gives Fate (design §3): a fixed <paramref name="Budget"/> of fate points that never regenerates,
/// and the <paramref name="Price"/> that says what they do to an anchor.
/// </summary>
public sealed record FateRules(decimal Budget, FatePrice Price)
{
    /// <summary>The rules of a scenario that says nothing about Fate: no points, so no placements.</summary>
    public static FateRules None { get; } = new(Budget: 0, new PercentagePrice(CostPer10Points: 1));

    /// <summary>The fate points a placement of <paramref name="shift"/> costs: percentage points or fate points, by the price.</summary>
    public decimal CostOf(int shift) => Price.CostOf(shift);
}
