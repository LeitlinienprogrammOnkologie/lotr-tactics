using LotrTactics.Core.Armies;
using LotrTactics.Core.Decisions;
using LotrTactics.Core.Maps;

namespace LotrTactics.Core.Runs;

/// <summary>Something an army did on the march.</summary>
internal abstract record ArmyMovement(Army Army);

/// <summary><see cref="ArmyMovement.Army"/> marched off from <paramref name="From"/> along a route to <paramref name="To"/>.</summary>
internal sealed record ArmyDeparture(Army Army, string From, string To) : ArmyMovement(Army);

/// <summary><see cref="ArmyMovement.Army"/> arrived at <paramref name="Place"/> at the end of a route.</summary>
internal sealed record ArmyArrival(Army Army, string Place) : ArmyMovement(Army);

/// <summary>
/// Moves armies along routes, as <see cref="Travel"/> moves companies. An army has one day of marching to spend each
/// tick, and a route takes it the route's travel days times its march pace (<see cref="Army.MarchPace"/>). On a route
/// it keeps going until it arrives; at a place it decides what to do (<see cref="ArmyDecisions"/>), and if it sets out,
/// spends what is left of the day on the new route.
/// </summary>
internal static class March
{
    /// <summary>
    /// Moves <paramref name="army"/> through one tick, adding what it did to <paramref name="movements"/>. It decides at
    /// places with what <paramref name="context"/> lets it know.
    /// </summary>
    /// <param name="threats">The armies that the armies deciding today fear.</param>
    /// <param name="delay">The part of the day the army has lost, such as to an incident, and does not march.</param>
    /// <returns>The army where it stands at the end of the tick.</returns>
    public static Army OneTick(Army army, DecisionContext context, BelievedThreats threats, List<ArmyMovement> movements, decimal delay = 0)
    {
        var map = context.Scenario.Map;
        decimal left = Travel.DaysPerTick - delay;
        while (left > 0)
        {
            if (army.Position is AtPlace at)
            {
                if (ArmyDecisions.Choose(army, at.Place, context, threats) is not { } route)
                {
                    break;
                }

                army = army with { Position = new OnRoute(route.Id, at.Place, route.OtherEnd(at.Place), 0) };
                movements.Add(new ArmyDeparture(army, at.Place, route.OtherEnd(at.Place)));
            }

            var on = (OnRoute)army.Position;
            decimal remaining = map.Route(on.Route).TravelDays * army.MarchPace - on.DaysTravelled;
            if (left < remaining)
            {
                army = army with { Position = on with { DaysTravelled = on.DaysTravelled + left } };
                break;
            }

            left -= remaining;
            army = army with { Position = new AtPlace(on.To) };
            movements.Add(new ArmyArrival(army, on.To));
        }

        return army;
    }
}
