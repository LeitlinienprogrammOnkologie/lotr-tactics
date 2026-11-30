namespace LotrTactics.Core.Placements;

/// <summary>
/// What the scenario gives Fate (design §3): a fixed <paramref name="Budget"/> of fate points that never regenerates,
/// and what a placement costs for every 10 percentage points it shifts an anchor's probability, up or down.
/// </summary>
public sealed record FateRules(decimal Budget, decimal CostPer10Points)
{
    /// <summary>The rules of a scenario that says nothing about Fate: no points, so no placements.</summary>
    public static FateRules None { get; } = new(Budget: 0, CostPer10Points: 1);

    /// <summary>The fate points a placement that shifts by <paramref name="shift"/> percentage points costs.</summary>
    public decimal CostOf(int shift) => Math.Abs(shift) * CostPer10Points / 10;
}
