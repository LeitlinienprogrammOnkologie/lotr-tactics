using LotrTactics.Core.Maps;

namespace LotrTactics.Core.Decisions;

/// <summary>
/// What a company or an army at a place makes of each thing it can do with its day, staying there or setting out along one of
/// the place's routes, as its goals are weighed one after another.
/// </summary>
/// <param name="map">The map it is on.</param>
/// <param name="here">The index of the place it is at, in the map's order.</param>
internal sealed class Choice(Map map, int here)
{
    /// <summary>The score of staying, then of each way on.</summary>
    private readonly double[] _scores = new double[map.WaysFrom(here).Length + 1];

    /// <summary>The place's routes in the map's order, each with the index of its far end.</summary>
    public ReadOnlySpan<(int Route, int Place)> Ways => map.WaysFrom(here);

    /// <summary>The route with the highest score, or null if none scores higher than staying. Ties go to the first.</summary>
    public Route? Best
    {
        get
        {
            int best = 0;
            for (int i = 1; i < _scores.Length; i++)
            {
                if (_scores[i] > _scores[best])
                {
                    best = i;
                }
            }

            return best == 0 ? null : map.Routes[Ways[best - 1].Route];
        }
    }

    /// <summary>How well being <paramref name="days"/> from a destination serves a goal: from 0, never, to 1, there.</summary>
    public static double Closeness(decimal? days) => days is { } d ? 1 / (1 + (double)d) : 0;

    /// <summary>
    /// Scores staying and each way on by how close it leaves the destination of a goal, times the goal's
    /// <paramref name="weight"/>.
    /// </summary>
    /// <param name="daysToGoal">How many days the destination is from each place.</param>
    /// <param name="costs">How many days each way takes, in their order.</param>
    /// <param name="lost">How many days staying loses, anywhere but at the destination.</param>
    public void Weigh(double weight, CostsToPlace daysToGoal, decimal[] costs, decimal lost)
    {
        var fromHere = daysToGoal.From(here);
        _scores[0] += weight * Closeness(fromHere == 0 ? 0 : fromHere + lost);
        for (int i = 0; i < costs.Length; i++)
        {
            _scores[i + 1] += weight * Closeness(costs[i] + daysToGoal.From(Ways[i].Place));
        }
    }

    /// <summary>Takes <paramref name="by"/> from the score of staying.</summary>
    public void LessStaying(double by) => _scores[0] -= by;

    /// <summary>Takes <paramref name="by"/> from the score of the way on with the index <paramref name="way"/>.</summary>
    public void LessTaking(int way, double by) => _scores[way + 1] -= by;
}
