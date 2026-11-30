using LotrTactics.Core.Placements;

namespace LotrTactics.Core.Scenarios;

/// <summary>
/// The scenario's fate budget (design §3). Its shape:
/// <code>
/// "fate": {
///   "budget": 12,          // fate points for the whole run, 0 or more; they never regenerate
///   "costPer10Points": 1   // fate points per 10 percentage points a placement shifts an anchor, more than 0
/// }
/// </code>
/// A scenario without "fate" gives Fate no points.
/// </summary>
public static partial class ScenarioFile
{
    private static FateRules Fate(FateData? data)
    {
        if (data is null)
        {
            return FateRules.None;
        }

        if (data.Budget < 0)
        {
            throw new FormatException($"fate.budget must be 0 or more, but is {data.Budget}.");
        }

        if (data.CostPer10Points <= 0)
        {
            throw new FormatException($"fate.costPer10Points must be more than 0, but is {data.CostPer10Points}.");
        }

        return new FateRules(data.Budget, data.CostPer10Points);
    }

    private sealed record FateData(decimal Budget, decimal CostPer10Points);
}
