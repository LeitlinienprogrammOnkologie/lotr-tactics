using LotrTactics.Core.Anchors;
using LotrTactics.Core.Placements;

namespace LotrTactics.Core.Scenarios;

/// <summary>
/// The scenario's fate budget, and what its points do (design §3). They have one of two prices (ADR-0010). One shifts any
/// anchor by percentage points:
/// <code>
/// "fate": {
///   "budget": 12,          // fate points for the whole run, 0 or more; they never regenerate
///   "costPer10Points": 1   // fate points per 10 percentage points a placement shifts an anchor, more than 0
/// }
/// </code>
/// The other multiplies the odds of the scenario's hinges (ScenarioFile.Hinges.cs), and every anchor needs a source:
/// <code>
/// "fate": {
///   "budget": 12,
///   "odds": {
///     "perPoint": 2,       // what a point for a hinge multiplies its odds by, and one against divides them by
///     "limit": 4,          // the most points on one hinge, for or against, before the early bonus
///     "early": {
///       "days": 30,        // the days a placement must have stood when its hinge rolls to count as early
///       "factor": 1.5      // how many times each point of an early placement counts
///     },
///     "withdrawal": {
///       "returns": 0.5     // the share, 0 to 1, a withdrawal returns of the points placed before its day, rounded down
///     }                    //   over all of them together; those placed that day come back in full
///   }
/// }
/// </code>
/// A scenario without "fate" gives Fate no points.
/// </summary>
public static partial class ScenarioFile
{
    /// <param name="anchors">The scenario's anchors, which must suit the price.</param>
    private static FateRules Fate(FateData? data, ScenarioList<Anchor> anchors)
    {
        if (data is null)
        {
            return FateRules.None;
        }

        if (data.Budget < 0)
        {
            throw new FormatException($"fate.budget must be 0 or more, but is {data.Budget}.");
        }

        switch (data.CostPer10Points, data.Odds)
        {
            case ({ } cost, null):
                return new FateRules(data.Budget, PercentagePriceOf(cost));
            case (null, { } odds):
                var rules = new FateRules(WholeBudget(data.Budget), OddsPriceOf(odds));
                CheckAnchorsForOdds(anchors);
                return rules;
            default:
                throw new FormatException("fate must say what its points do, with either \"costPer10Points\" or \"odds\" and not both.");
        }
    }

    private static PercentagePrice PercentagePriceOf(decimal cost) =>
        cost > 0
            ? new PercentagePrice(cost)
            : throw new FormatException($"fate.costPer10Points must be more than 0, but is {cost}.");

    /// <summary>The budget of a scenario with the odds price, where a placement is a whole number of points.</summary>
    private static decimal WholeBudget(decimal budget) =>
        decimal.IsInteger(budget)
            ? budget
            : throw new FormatException($"fate.budget must be a whole number with fate.odds, where Fate places whole points, but is {budget}.");

    private static OddsPrice OddsPriceOf(OddsData data)
    {
        if (!(data.PerPoint > 1 && double.IsFinite(data.PerPoint)))
        {
            throw new FormatException($"fate.odds.perPoint must be a number more than 1, but is {data.PerPoint}.");
        }

        if (data.Limit < 1)
        {
            throw new FormatException($"fate.odds.limit must be 1 or more, but is {data.Limit}.");
        }

        if (data.Early.Days < 1)
        {
            throw new FormatException($"fate.odds.early.days must be 1 or more, but is {data.Early.Days}.");
        }

        if (!(data.Early.Factor >= 1 && double.IsFinite(data.Early.Factor)))
        {
            throw new FormatException($"fate.odds.early.factor must be a number, 1 or more, but is {data.Early.Factor}.");
        }

        if (data.Withdrawal.Returns is < 0 or > 1)
        {
            throw new FormatException($"fate.odds.withdrawal.returns must be a share from 0 to 1, but is {data.Withdrawal.Returns}.");
        }

        return new OddsPrice(data.PerPoint, data.Limit, data.Early.Days, data.Early.Factor, data.Withdrawal.Returns);
    }

    private sealed record FateData(decimal Budget, decimal? CostPer10Points = null, OddsData? Odds = null);

    private sealed record OddsData(double PerPoint, int Limit, EarlyData Early, WithdrawalData Withdrawal);

    private sealed record EarlyData(int Days, double Factor);

    private sealed record WithdrawalData(decimal Returns);
}
