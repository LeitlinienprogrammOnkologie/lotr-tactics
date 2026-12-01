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
/// fall back on a fortified place its side owns, and one that has not seen the enemy marches on. Who owns a place is
/// open to see, like the map.
/// </para>
/// <para>Ties go to the action considered first: staying, then the routes in the map's order. An army with no goals stays.</para>
/// </remarks>
internal static class ArmyDecisions
{
    public static CompanyAction Choose(Army army, string place, DecisionContext context)
    {
        var map = context.Scenario.Map;
        var actions = new List<CompanyAction> { new Stay() };
        actions.AddRange(map.RoutesFrom(place).Select(r => new TakeRoute(r.Id)));

        decimal RouteCost(Route route) => route.TravelDays * army.MarchPace;
        decimal lost = map.RoutesFrom(place).Select(RouteCost).Append(Travel.DaysPerTick).Min();
        var scores = new double[actions.Count];
        foreach (var goal in army.Goals)
        {
            string destination = goal switch
            {
                PlaceGoal toPlace => toPlace.Place,
                _ => throw new NotSupportedException($"An army's {goal.GetType().Name} cannot be scored yet."),
            };
            var daysToGoal = map.CostsTo(destination, RouteCost);
            for (int i = 0; i < actions.Count; i++)
            {
                scores[i] += goal.Weight * CompanyDecisions.Closeness(CompanyDecisions.DaysToGoalAfter(actions[i], place, daysToGoal, RouteCost, map, lost));
            }
        }

        double caution = context.Scenario.Battles.ArmyCaution;
        if (caution > 0 && army.Goals.Count > 0)
        {
            var danger = Danger(army, context);
            for (int i = 0; i < actions.Count; i++)
            {
                scores[i] -= caution * danger(LeadsTo(actions[i], place, map));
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

    /// <summary>The place <paramref name="action"/>, taken at <paramref name="place"/>, leads to.</summary>
    private static string LeadsTo(CompanyAction action, string place, Map map) =>
        action switch
        {
            Stay => place,
            TakeRoute take => map.Route(take.Route).OtherEnd(place),
            _ => throw new NotSupportedException($"A {action.GetType().Name} cannot be scored yet."),
        };

    /// <summary>
    /// How much danger <paramref name="army"/>'s faction believes waits at each place, from the hostile armies it believes
    /// outnumber the army, as <see cref="ArmyDecisions"/> describes.
    /// </summary>
    private static Func<string, double> Danger(Army army, DecisionContext context)
    {
        var scenario = context.Scenario;
        var side = SideOf(army.Faction, scenario);
        int strength = Math.Max(army.Strength, 1);
        var threats = new List<(IReadOnlyDictionary<string, decimal> DaysFrom, double Advantage)>();
        var believed = context.Beliefs.Of(army.Faction).Armies
            .Where(b => !string.Equals(b.Key, army.Id, StringComparison.Ordinal) && side.Opposes(SideOf(b.Value.Faction, scenario)))
            .GroupBy(b => b.Value.Place, StringComparer.Ordinal)
            .OrderBy(g => g.Key, StringComparer.Ordinal);
        foreach (var armiesThere in believed)
        {
            double advantage = (double)armiesThere.Sum(b => b.Value.Strength) / strength - 1;
            if (advantage > 0)
            {
                threats.Add((scenario.Map.CostsTo(armiesThere.Key, r => r.TravelDays), advantage));
            }
        }

        return place =>
        {
            double danger = threats.Sum(t => t.Advantage * CompanyDecisions.Closeness(t.DaysFrom.TryGetValue(place, out decimal days) ? days : null));
            return context.OwnerOf(place) is { } owner && SideOf(owner, scenario) == side
                ? danger / (1 + scenario.Battles.FortificationsFactor * scenario.FortificationsOf(place))
                : danger;
        };
    }

    private static Side SideOf(string faction, Scenario scenario) =>
        Dispositions.SideOf(scenario.Factions.First(f => string.Equals(f.Id, faction, StringComparison.Ordinal)).Disposition);
}
