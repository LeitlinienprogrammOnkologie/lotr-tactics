using LotrTactics.Core.Armies;
using LotrTactics.Core.Maps;

namespace LotrTactics.Core.Decisions;

/// <summary>
/// The utility AI (design §7, ADR-0002), for an army at a place: the same approach as <see cref="CompanyDecisions"/>.
/// Each possible action, staying or setting out along one of the place's routes, is scored against the army's weighted
/// goals, and the army takes the action with the highest total.
/// </summary>
/// <remarks>
/// A "reach a place" goal scores an action by how close it leaves the place: 1 / (1 + the days of marching to it after
/// the action), times the goal's weight. A route takes its travel days times the army's march pace; staying counts the
/// day lost, unless the army is already there. A place that can't be reached scores 0. Ties go to the action considered
/// first: staying, then the routes in the map's order. An army with no goals stays.
/// </remarks>
internal static class ArmyDecisions
{
    public static CompanyAction Choose(Army army, string place, DecisionContext context)
    {
        var map = context.Scenario.Map;
        var actions = new List<CompanyAction> { new Stay() };
        actions.AddRange(map.RoutesFrom(place).Select(r => new TakeRoute(r.Id)));

        decimal RouteCost(Route route) => route.TravelDays * army.MarchPace;
        var scores = new double[actions.Count];
        foreach (var goal in army.Goals)
        {
            string destination = goal switch
            {
                ReachPlaceGoal reach => reach.Place,
                _ => throw new NotSupportedException($"An army's {goal.GetType().Name} cannot be scored yet."),
            };
            var daysToGoal = map.CostsTo(destination, RouteCost);
            for (int i = 0; i < actions.Count; i++)
            {
                scores[i] += goal.Weight * CompanyDecisions.Closeness(CompanyDecisions.DaysToGoalAfter(actions[i], place, daysToGoal, RouteCost, map));
            }
        }

        int best = 0;
        for (int i = 1; i < actions.Count; i++)
        {
            if (scores[i] > scores[best])
            {
                best = i;
            }
        }

        return actions[best];
    }
}
