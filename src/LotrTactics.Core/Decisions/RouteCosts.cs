using LotrTactics.Core.Maps;

namespace LotrTactics.Core.Decisions;

/// <summary>
/// How a character weighs a route when choosing a way to a goal (design §4, §7), in travel days: the route's own
/// travel days, times the character's <see cref="RoutePreference"/> for it if they have one, plus what their
/// <see cref="Caution"/> makes of the danger on it.
/// </summary>
/// <remarks>
/// <para>
/// The danger on a route is its own danger times <see cref="Caution.DangerWeight"/>, plus
/// <see cref="Caution.HunterWeight"/> for each hunter believed near it. A hunter is a character of one of the
/// <see cref="Caution.HunterFactions"/> whose position the character's faction holds a sighting of, no more than
/// <see cref="Caution.StaleAfter"/> days old. Older sightings are ignored. A hunter believed at a place is near every
/// route from it; one believed on a route is near that route.
/// </para>
/// <para>
/// Only the character's faction's beliefs are read, never where anyone truly is (ADR-0002). A factionless character
/// believes nothing, so only a route's own danger weighs on them.
/// </para>
/// </remarks>
internal static class RouteCosts
{
    /// <summary>What each route costs <paramref name="character"/> on the tick of <paramref name="context"/>. Never below 0.</summary>
    public static Func<Route, decimal> Of(string character, DecisionContext context)
    {
        var who = context.Scenario.Character(character);
        var caution = who.Caution;
        var preferences = who.RoutePreferences;
        if (preferences.Count == 0 && caution.DangerWeight == 0 && caution.HunterWeight == 0)
        {
            return route => route.TravelDays;
        }

        var factors = preferences.ToDictionary(p => p.Route, p => p.Factor, StringComparer.Ordinal);
        var hunters = HuntersBelievedNear(character, caution, context);
        return route =>
            (route.TravelDays * factors.GetValueOrDefault(route.Id, 1m))
            + (caution.DangerWeight * (decimal)route.Danger)
            + (caution.HunterWeight * hunters.Near(route));
    }

    private static Hunters HuntersBelievedNear(string character, Caution caution, DecisionContext context)
    {
        var hunters = new Hunters();
        if (caution.HunterWeight == 0 || context.BeliefsOf(character) is not { } beliefs)
        {
            return hunters;
        }

        foreach (var (hunter, belief) in beliefs.Characters)
        {
            if (context.Scenario.FactionOf(hunter) is not { } faction
                || !caution.HunterFactions.Contains(faction, StringComparer.Ordinal)
                || belief.IsStaleOn(context.Tick, caution.StaleAfter))
            {
                continue;
            }

            switch (belief.Position)
            {
                case AtPlace at:
                    hunters.AtPlace[at.Place] = hunters.AtPlace.GetValueOrDefault(at.Place) + 1;
                    break;
                case OnRoute on:
                    hunters.OnRoute[on.Route] = hunters.OnRoute.GetValueOrDefault(on.Route) + 1;
                    break;
                default:
                    throw new NotSupportedException($"A hunter believed at a {belief.Position.GetType().Name} cannot be weighed yet.");
            }
        }

        return hunters;
    }

    /// <summary>How many hunters are believed at each place and on each route.</summary>
    private sealed class Hunters
    {
        public Dictionary<string, int> AtPlace { get; } = new(StringComparer.Ordinal);

        public Dictionary<string, int> OnRoute { get; } = new(StringComparer.Ordinal);

        /// <summary>The hunters believed near <paramref name="route"/>: on it, or at either of its ends.</summary>
        public int Near(Route route) =>
            OnRoute.GetValueOrDefault(route.Id) + AtPlace.GetValueOrDefault(route.PlaceA) + AtPlace.GetValueOrDefault(route.PlaceB);
    }
}
