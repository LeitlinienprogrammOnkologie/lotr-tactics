using LotrTactics.Core.Characters;
using LotrTactics.Core.Maps;
using LotrTactics.Core.Runs;

namespace LotrTactics.Core.Decisions;

/// <summary>Where a goal of <paramref name="Member"/>'s leads, and how much it matters.</summary>
internal readonly record struct Aim(string Member, string Destination, double Weight);

/// <summary>
/// The utility AI (design §7, ADR-0002), for a company at a place. Each possible action, staying there or setting out
/// along one of the place's routes, is scored against the weighted goals of every member, and the company takes the action
/// with the highest total. A goal reads the world only through the <see cref="DecisionContext"/>: the map, which is common
/// knowledge, and the member's faction's beliefs.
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
/// Ties go to the action considered first: staying, then the routes in the map's order. So a company already where every
/// goal of its members that leads somewhere leads stays, and has nothing to weigh: each of those goals scores staying 1
/// times its weight, and no action more.
/// Each member weighs routes in their own way (<see cref="RouteCosts"/>): with no caution or route preferences, a
/// route counts its travel days; a cautious member also counts the danger they believe is on it, in travel days, so
/// the quickest way is the one that is quickest once danger has been added.
/// </remarks>
internal static class CompanyDecisions
{
    /// <returns>The route <paramref name="company"/> sets out along, or null if it stays at <paramref name="place"/>.</returns>
    public static Route? Choose(Company company, string place, DecisionContext context)
    {
        var aims = context.Aims;
        if (!FindAims(aims, company, place, context))
        {
            return null;
        }

        context.Work.Decided();
        var map = context.Scenario.Map;
        int here = map.IndexOfPlace(place);
        var choice = new Choice(map, here);
        decimal[] costs = new decimal[choice.Ways.Length];
        string? weighing = null;
        RouteCosts? routeCosts = null;
        foreach (var aim in aims)
        {
            if (routeCosts is null || !ReferenceEquals(aim.Member, weighing))
            {
                weighing = aim.Member;
                routeCosts = RouteCosts.Of(aim.Member, context);
                for (int i = 0; i < costs.Length; i++)
                {
                    costs[i] = routeCosts.Of(choice.Ways[i].Route, here, choice.Ways[i].Place);
                }
            }

            choice.Weigh(aim.Weight, routeCosts.To(aim.Destination), costs, Travel.DaysPerTick);
        }

        return choice.Best;
    }

    /// <summary>
    /// Finds where the goals of the members of <paramref name="company"/> who act lead, in order, without those that lead
    /// nowhere, and puts that in <paramref name="aims"/> in place of what was there.
    /// </summary>
    /// <returns>Whether any leads away from <paramref name="place"/>, where the company is.</returns>
    private static bool FindAims(List<Aim> aims, Company company, string place, DecisionContext context)
    {
        bool leadAway = false;
        aims.Clear();
        for (int m = 0; m < company.Members.Count; m++)
        {
            string member = company.Members[m];
            if (!context.Acts(member))
            {
                continue;
            }

            var goals = context.GoalsOf(member);
            for (int i = 0; i < goals.Count; i++)
            {
                if (DestinationOf(goals[i], member, company, place, context) is { } destination)
                {
                    aims.Add(new Aim(member, destination, goals[i].Weight));
                    leadAway |= !string.Equals(destination, place, StringComparison.Ordinal);
                }
            }
        }

        return leadAway;
    }

    /// <summary>
    /// Where <paramref name="member"/>'s <paramref name="goal"/> leads <paramref name="company"/>, which is at
    /// <paramref name="place"/>, or null if it leads nowhere.
    /// </summary>
    private static string? DestinationOf(Goal goal, string member, Company company, string place, DecisionContext context) =>
        goal switch
        {
            PlaceGoal toPlace => toPlace.Place,
            HuntGoal hunt => Hunting.Destination(hunt, context.BeliefsOf(member)?.WhereIs(hunt.Character), company.Id, place, context),
            HuntItemGoal hunt => Hunting.Destination(hunt, member, company.Id, place, context),
            AcquireItemGoal acquire => Pursuit(acquire, member, company, context),
            SwayFactionGoal sway => context.WhereLeaderIs(sway.Faction) is { } leader && !company.Has(leader.Leader) ? leader.Place : null,
            _ => throw new NotSupportedException($"A {goal.GetType().Name} cannot be scored yet."),
        };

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
    /// Whether <paramref name="company"/>, having spotted <paramref name="spotted"/>, wants to fall upon it (design §9):
    /// whether a goal of one of its members who act would be served by it. A hunt for a character is, if the character is
    /// in the spotted company; a hunt for an item, or the pull of its lure, if the member's faction believes someone in
    /// the spotted company holds it. A company that wants nothing of the other, such as one fleeing its hunters, only
    /// learns where it is.
    /// </summary>
    public static bool FallsUpon(Company company, Company spotted, DecisionContext context)
    {
        for (int m = 0; m < company.Members.Count; m++)
        {
            string member = company.Members[m];
            if (!context.Acts(member))
            {
                continue;
            }

            var goals = context.GoalsOf(member);
            for (int i = 0; i < goals.Count; i++)
            {
                if (Serves(goals[i], member, spotted, context))
                {
                    return true;
                }
            }
        }

        return false;
    }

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
