using LotrTactics.Core.Characters;
using LotrTactics.Core.Maps;
using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;

namespace LotrTactics.Core.Decisions;

/// <summary>Something a company at a place can do with its day.</summary>
public abstract record CompanyAction;

/// <summary>Stay at the place.</summary>
public sealed record Stay : CompanyAction;

/// <summary>Set out along <paramref name="Route"/>.</summary>
public sealed record TakeRoute(string Route) : CompanyAction;

/// <summary>
/// The first version of the utility AI (design §7, ADR-0002), for a company at a place. Each possible action is
/// scored against the weighted goals of every member, and the company takes the action with the highest total.
/// </summary>
/// <remarks>
/// A "reach a place" goal scores an action by how close it leaves the goal: 1 / (1 + the travel days to the goal
/// after taking it), times the goal's weight. Taking a route counts its own travel days plus the quickest way on
/// from its far end. Staying counts the day lost, unless the company is already at the goal. A goal that can't be
/// reached scores 0. Ties go to the action considered first: staying, then the routes in the map's order.
/// The map is common knowledge, so this needs no beliefs yet.
/// </remarks>
internal static class CompanyDecisions
{
    public static CompanyAction Choose(Company company, string place, Scenario scenario)
    {
        var map = scenario.Map;
        var actions = new List<CompanyAction> { new Stay() };
        actions.AddRange(map.RoutesFrom(place).Select(r => new TakeRoute(r.Id)));

        var scores = new double[actions.Count];
        foreach (string member in company.Members)
        {
            foreach (var goal in scenario.Character(member).Goals)
            {
                var serves = Scorer(goal, place, map);
                for (int i = 0; i < actions.Count; i++)
                {
                    scores[i] += goal.Weight * serves(actions[i]);
                }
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

    /// <summary>How well each action, taken at <paramref name="place"/>, serves <paramref name="goal"/>: from 0 to 1.</summary>
    private static Func<CompanyAction, double> Scorer(Goal goal, string place, Map map)
    {
        switch (goal)
        {
            case ReachPlaceGoal reach:
                var daysToGoal = map.TravelDaysTo(reach.Place);
                return action => Closeness(DaysToGoalAfter(action, place, daysToGoal, map));
            default:
                throw new NotSupportedException($"A {goal.GetType().Name} cannot be scored yet.");
        }
    }

    private static decimal? DaysToGoalAfter(CompanyAction action, string place, IReadOnlyDictionary<string, decimal> daysToGoal, Map map)
    {
        switch (action)
        {
            case Stay:
                return daysToGoal.TryGetValue(place, out decimal fromHere) ? (fromHere == 0 ? 0 : fromHere + Travel.DaysPerTick) : null;
            case TakeRoute take:
                var route = map.Route(take.Route);
                return daysToGoal.TryGetValue(route.OtherEnd(place), out decimal fromThere) ? route.TravelDays + fromThere : null;
            default:
                throw new NotSupportedException($"A {action.GetType().Name} cannot be scored yet.");
        }
    }

    private static double Closeness(decimal? days) => days is { } d ? 1 / (1 + (double)d) : 0;
}
