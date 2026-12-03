using LotrTactics.Core.Characters;
using LotrTactics.Core.Maps;
using LotrTactics.Core.Runs;

namespace LotrTactics.Core.Decisions;

/// <summary>Something a company or an army at a place can do with its day: stay there, or set out along a route.</summary>
public abstract record PlaceAction;

/// <summary>Stay at the place.</summary>
public sealed record Stay : PlaceAction;

/// <summary>Set out along <paramref name="Route"/>.</summary>
public sealed record TakeRoute(string Route) : PlaceAction;

/// <summary>
/// The utility AI (design §7, ADR-0002), for a company at a place. Each possible action is scored against the weighted
/// goals of every member, and the company takes the action with the highest total. A goal reads the world only through
/// the <see cref="DecisionContext"/>: the map, which is common knowledge, and the member's faction's beliefs.
/// </summary>
/// <remarks>
/// Goals that lead somewhere score an action by how close it leaves their destination: 1 / (1 + the travel days to it
/// after taking the action), times the goal's weight. Taking a route counts its own travel days plus the quickest way
/// on from its far end. Staying counts the day lost, unless the company is already there. A destination that can't be
/// reached scores 0. A goal to reach, hold, capture or protect a place has that place as its destination, so a company
/// makes for it and stays once there; a hunt goal's comes from <see cref="Hunting"/>;
/// the pull of an item's lure leads where the member's faction believes the item's holder is.
/// A goal to sway a faction leads where the faction's leader is at the start of the day, or the place they are making for
/// if they are on a route (<see cref="DecisionContext.WhereLeaderIs"/>), so an envoy follows a leader who moves. It leads
/// nowhere for a faction with no leader, or for an envoy who travels with the leader already.
/// A goal with no destination, such as a hunt for an item the hunter's own faction holds, scores every action 0.
/// Ties go to the action considered first: staying, then the routes in the map's order.
/// Each member weighs routes in their own way (<see cref="RouteCosts"/>): with no caution or route preferences, a
/// route counts its travel days; a cautious member also counts the danger they believe is on it, in travel days, so
/// the quickest way is the one that is quickest once danger has been added.
/// </remarks>
internal static class CompanyDecisions
{
    public static PlaceAction Choose(Company company, string place, DecisionContext context)
    {
        context.Work.Decided();
        var map = context.Scenario.Map;
        var actions = new List<PlaceAction> { new Stay() };
        actions.AddRange(map.RoutesFrom(place).Select(r => new TakeRoute(r.Id)));

        var scores = new double[actions.Count];
        foreach (string member in company.Members.Where(context.Acts))
        {
            var routeCost = RouteCosts.Of(member, context);
            foreach (var goal in context.GoalsOf(member))
            {
                var serves = Scorer(goal, member, company, place, routeCost, context);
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

    /// <summary>
    /// How well each action, taken by <paramref name="company"/> at <paramref name="place"/>, serves
    /// <paramref name="member"/>'s <paramref name="goal"/>: from 0 to 1.
    /// </summary>
    /// <param name="routeCost">What each route costs <paramref name="member"/>, in travel days.</param>
    private static Func<PlaceAction, double> Scorer(
        Goal goal, string member, Company company, string place, Func<Route, decimal> routeCost, DecisionContext context)
    {
        string? destination = goal switch
        {
            PlaceGoal toPlace => toPlace.Place,
            HuntGoal hunt => Hunting.Destination(hunt, context.BeliefsOf(member)?.WhereIs(hunt.Character), company.Id, place, context),
            HuntItemGoal hunt => Hunting.Destination(hunt, member, company.Id, place, context),
            AcquireItemGoal acquire => Pursuit(acquire, member, company, context),
            SwayFactionGoal sway => context.WhereLeaderIs(sway.Faction) is { } leader && !company.Has(leader.Leader) ? leader.Place : null,
            _ => throw new NotSupportedException($"A {goal.GetType().Name} cannot be scored yet."),
        };
        if (destination is null)
        {
            return _ => 0;
        }

        var map = context.Scenario.Map;
        var daysToGoal = map.CostsTo(destination, routeCost, context.Work);
        return action => Closeness(DaysToGoalAfter(action, place, daysToGoal, routeCost, map));
    }

    /// <summary>
    /// Where the pull of <paramref name="acquire"/>'s item draws <paramref name="member"/>: the place their faction believes
    /// the item's holder is at or making for (ADR-0002). Nowhere if the faction has no such belief, or believes the holder
    /// travels in <paramref name="company"/> already, since a companion acts on the pull by trying to take the item.
    /// </summary>
    private static string? Pursuit(AcquireItemGoal acquire, string member, Company company, DecisionContext context) =>
        context.BeliefsOf(member) is { } beliefs && beliefs.WhoHolds(acquire.Item) is { } holder && !company.Has(holder.Holder)
            ? beliefs.WhereIs(holder.Holder)?.Place
            : null;

    /// <summary>
    /// How many days from <paramref name="place"/> to a destination are left after <paramref name="action"/>, given
    /// <paramref name="daysToGoal"/> from each place, or null if the destination can't be reached that way. Staying away
    /// from the destination loses <paramref name="lost"/> days: a whole day unless the caller says otherwise.
    /// </summary>
    internal static decimal? DaysToGoalAfter(
        PlaceAction action,
        string place,
        IReadOnlyDictionary<string, decimal> daysToGoal,
        Func<Route, decimal> routeCost,
        Map map,
        decimal lost = Travel.DaysPerTick)
    {
        switch (action)
        {
            case Stay:
                return daysToGoal.TryGetValue(place, out decimal fromHere) ? (fromHere == 0 ? 0 : fromHere + lost) : null;
            case TakeRoute take:
                var route = map.Route(take.Route);
                return daysToGoal.TryGetValue(route.OtherEnd(place), out decimal fromThere) ? routeCost(route) + fromThere : null;
            default:
                throw new NotSupportedException($"A {action.GetType().Name} cannot be scored yet.");
        }
    }

    /// <summary>How well being <paramref name="days"/> from a destination serves a goal: from 0, never, to 1, there.</summary>
    internal static double Closeness(decimal? days) => days is { } d ? 1 / (1 + (double)d) : 0;

    /// <summary>
    /// Whether <paramref name="company"/>, having spotted <paramref name="spotted"/>, wants to fall upon it (design §9):
    /// whether a goal of one of its members who act would be served by it. A hunt for a character is, if the character is
    /// in the spotted company; a hunt for an item, or the pull of its lure, if the member's faction believes someone in
    /// the spotted company holds it. A company that wants nothing of the other, such as one fleeing its hunters, only
    /// learns where it is.
    /// </summary>
    public static bool FallsUpon(Company company, Company spotted, DecisionContext context) =>
        company.Members.Where(context.Acts).Any(member => context.GoalsOf(member).Any(goal => Serves(goal, member, spotted, context)));

    /// <summary>Whether falling upon <paramref name="spotted"/> serves <paramref name="member"/>'s <paramref name="goal"/>.</summary>
    private static bool Serves(Goal goal, string member, Company spotted, DecisionContext context) =>
        goal switch
        {
            HuntGoal hunt => spotted.Has(hunt.Character),
            HuntItemGoal hunt => context.BeliefsOf(member)?.WhoHolds(hunt.Item) is { } holder && spotted.Has(holder.Holder),
            AcquireItemGoal acquire => context.BeliefsOf(member)?.WhoHolds(acquire.Item) is { } holder && spotted.Has(holder.Holder),
            _ => false,
        };
}
