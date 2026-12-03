using LotrTactics.Core.Armies;
using LotrTactics.Core.Beliefs;
using LotrTactics.Core.Factions;
using LotrTactics.Core.Maps;
using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;

namespace LotrTactics.Core.Decisions;

/// <summary>
/// The utility AI (design §7, ADR-0002), for an army at a place: the same approach as <see cref="CompanyDecisions"/>.
/// Each possible action, staying or setting out along one of the place's routes, is scored against the army's weighted
/// goals, less the danger its faction believes waits where the action leads, and the army takes the action with the
/// highest total.
/// </summary>
/// <remarks>
/// <para>
/// Every goal of an army is tied to a place (<see cref="PlaceGoal"/>): reaching, holding, capturing or protecting it.
/// Each scores an action by how close it leaves the place: 1 / (1 + the days of marching to it after the action), times
/// the goal's weight. A route takes its travel days times the army's march pace. Staying counts the time lost, unless
/// the army is already there: a day, or less at a place where the army's quickest route takes less than a day, since by
/// then it could have marched that route and decided again. A place that can't be reached scores 0. So an army marches
/// on the place it would capture and, once there, stays to hold it; one already at the place it holds stays unless
/// other goals outweigh holding.
/// </para>
/// <para>
/// Counting the time lost this way makes an army settle rather than swing back and forth, as it otherwise would between
/// two goals close together. Setting out along a route never scores more than staying at its far end would, since
/// staying there loses no more time than the route took. So each route an army takes scores more than staying where it
/// was, and staying where it arrives scores at least as much again: within a day, and on any day its faction learns
/// nothing new, an army never comes back to a place it has left.
/// </para>
/// <para>
/// Danger comes only from the hostile armies the army's faction believes in (<see cref="FactionBeliefs.Armies"/>), never
/// from where armies truly are. The believed strength at each place is added up, and where it outnumbers the army, its
/// advantage is the share by which it does: 2,000 against 1,000 is an advantage of 1. A place's danger is each such
/// advantage times 1 / (1 + the travel days from where those armies are believed to be), divided, at a place the army's
/// side owns, by 1 plus the scenario's fortifications factor times its fortifications, since there the army would be
/// harder to hurt. An action is scored down by the army caution (<see cref="BattleRules.ArmyCaution"/>) times the danger
/// of where it leads: the place itself for staying, the route's far end for setting out. So an outnumbered army tends to
/// make for a fortified place its side owns, and one that has not seen the enemy marches on. Who owns a place, and the
/// side each faction is on, are open to see, like the map, so an army reads both as they are now.
/// </para>
/// <para>
/// Ties go to the action considered first: staying, then the routes in the map's order. An army with no goals stays, and so
/// does one already where all its goals lead while its faction believes in no armies that outnumber it: nothing is closer,
/// and there is no danger to keep away from, so it has nothing to weigh. Nothing is drawn, so an army that stays decides as it
/// did the day before until something it goes on changes (<see cref="BelievedThreats"/>).
/// </para>
/// </remarks>
internal static class ArmyDecisions
{
    /// <param name="threats">The armies each faction believes in and has to fear, and what each army decided last.</param>
    /// <returns>The route <paramref name="army"/> sets out along, or null if it stays at <paramref name="place"/>.</returns>
    public static Route? Choose(Army army, string place, DecisionContext context, BelievedThreats threats)
    {
        if (!threats.StillHolds(army, context, out var route))
        {
            var hostile = threats.HostileTo(army, context);
            route = Choose(army, place, context, BelievedThreats.Outnumbering(army, hostile, context.Scenario.Map));
            threats.Keep(army, hostile, route, context);
        }

        return route;
    }

    /// <param name="feared">The armies that outnumber <paramref name="army"/>.</param>
    private static Route? Choose(Army army, string place, DecisionContext context, List<Threat> feared)
    {
        double caution = context.Scenario.Battles.ArmyCaution;
        if (feared.Count == 0 && !army.Goals.Any(goal => !string.Equals(DestinationOf(goal), place, StringComparison.Ordinal)))
        {
            return null;
        }

        context.Work.Decided();
        var map = context.Scenario.Map;
        int here = map.IndexOfPlace(place);
        var choice = new Choice(map, here);
        decimal[] costs = new decimal[choice.Ways.Length];
        decimal lost = Travel.DaysPerTick;
        for (int i = 0; i < costs.Length; i++)
        {
            costs[i] = map.Routes[choice.Ways[i].Route].TravelDays * army.MarchPace;
            lost = Math.Min(lost, costs[i]);
        }

        foreach (var goal in army.Goals)
        {
            choice.Weigh(goal.Weight, map.DaysTo(DestinationOf(goal), army.MarchPace), costs, lost);
        }

        if (feared.Count > 0)
        {
            var side = context.SideOf(army.Faction);
            choice.LessStaying(caution * Danger(here, feared, side, context));
            for (int i = 0; i < costs.Length; i++)
            {
                choice.LessTaking(i, caution * Danger(choice.Ways[i].Place, feared, side, context));
            }
        }

        return choice.Best;
    }

    private static string DestinationOf(Goal goal) =>
        goal switch
        {
            PlaceGoal toPlace => toPlace.Place,
            _ => throw new NotSupportedException($"An army's {goal.GetType().Name} cannot be scored yet."),
        };

    /// <summary>
    /// How much danger waits at a place for an army on <paramref name="side"/> from the armies that outnumber it, as
    /// <see cref="ArmyDecisions"/> describes.
    /// </summary>
    /// <param name="place">The place's index in the map's order.</param>
    private static double Danger(int place, List<Threat> feared, Side side, DecisionContext context)
    {
        double danger = 0;
        foreach (var threat in feared)
        {
            danger += threat.Advantage * Choice.Closeness(threat.DaysTo.From(place));
        }

        string id = context.Scenario.Map.Places[place].Id;
        return context.OwnerOf(id) is { } owner && context.SideOf(owner) == side ? danger / context.Scenario.ProtectionAt(id) : danger;
    }
}
