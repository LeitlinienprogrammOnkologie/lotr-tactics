using LotrTactics.Core.Characters;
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
internal sealed class RouteCosts
{
    private readonly Map _map;
    private readonly WorkCounter _work;
    private readonly decimal[]? _undisturbed;
    private readonly decimal _hunterWeight;
    private readonly List<(int Spot, int Hunters)> _hunters;
    private readonly Dictionary<int, CheapestWays> _ways = [];

    /// <param name="undisturbed">
    /// What each route costs in the map's order, without the hunters near it, or null if it is the route's travel days alone.
    /// </param>
    /// <param name="hunters">How many hunters are believed at each place and on each route where there are any, by its spot (<see cref="Map.SpotOf"/>).</param>
    internal RouteCosts(Map map, WorkCounter work, decimal[]? undisturbed = null, decimal hunterWeight = 0, List<(int Spot, int Hunters)>? hunters = null)
    {
        _map = map;
        _work = work;
        _undisturbed = undisturbed;
        _hunterWeight = hunterWeight;
        _hunters = hunters ?? [];
    }

    /// <summary>What each route costs <paramref name="character"/> on the tick of <paramref name="context"/>. Never below 0.</summary>
    public static RouteCosts Of(string character, DecisionContext context)
    {
        var who = context.Scenario.Character(character);
        return who.RoutePreferences.Count == 0 && who.Caution is { DangerWeight: 0, HunterWeight: 0 }
            ? context.Routes.TravelDaysAlone
            : context.Routes.WeighedBy(who, context.FactionOf(character), HuntersBelievedNear(who, context));
    }

    /// <summary>What the route with the index <paramref name="route"/> costs, from the place with one index to that with another.</summary>
    public decimal Of(int route, int from, int to)
    {
        if (_undisturbed is null)
        {
            return _map.Routes[route].TravelDays;
        }

        if (_hunters.Count == 0)
        {
            return _undisturbed[route];
        }

        int near = 0;
        int spot = _map.SpotOfRoute(route);
        foreach (var (at, hunters) in _hunters)
        {
            near += at == spot || at == from || at == to ? hunters : 0;
        }

        return _undisturbed[route] + (_hunterWeight * near);
    }

    /// <summary>
    /// The least cost of getting to <paramref name="destination"/> from each place: the map's own travel days for a character
    /// who weighs routes by those alone, and a search of the map for one who weighs them in their own way.
    /// </summary>
    public CostsToPlace To(string destination)
    {
        if (_undisturbed is null)
        {
            return _map.DaysTo(destination);
        }

        int to = _map.IndexOfPlace(destination);
        if (!_ways.TryGetValue(to, out var ways))
        {
            _ways.Add(to, ways = new CheapestWays(_map, to, Of, _work));
        }

        return new CostsToPlace(ways);
    }

    /// <summary>Whether these are the costs to someone who counts <paramref name="hunterWeight"/> for each of <paramref name="hunters"/> near a route.</summary>
    public bool AreWith(decimal hunterWeight, List<(int Spot, int Hunters)> hunters) =>
        _hunterWeight == hunterWeight && _hunters.SequenceEqual(hunters);

    /// <summary>How many hunters <paramref name="who"/> believes are at each place and on each route where there are any, in the order of their spots.</summary>
    private static List<(int Spot, int Hunters)> HuntersBelievedNear(Character who, DecisionContext context)
    {
        var caution = who.Caution;
        var near = new List<(int Spot, int Hunters)>();
        if (caution.HunterWeight == 0 || context.BeliefsOf(who.Id) is not { } beliefs)
        {
            return near;
        }

        var known = beliefs.OfCharacters;
        for (int k = 0; k < known.Count; k++)
        {
            var belief = known.Beliefs[k];
            if (belief.IsStaleOn(context.Tick, caution.StaleAfter)
                || context.FactionOf(known.Ids[k]) is not { } faction
                || !caution.HunterFactions.Contains(faction, StringComparer.Ordinal))
            {
                continue;
            }

            int spot = context.Scenario.Map.SpotOf(belief.Position);
            int i = 0;
            while (i < near.Count && near[i].Spot < spot)
            {
                i++;
            }

            if (i < near.Count && near[i].Spot == spot)
            {
                near[i] = (spot, near[i].Hunters + 1);
            }
            else
            {
                near.Insert(i, (spot, 1));
            }
        }

        return near;
    }
}

/// <summary>
/// What the routes of a map cost the characters of a run (<see cref="RouteCosts"/>), kept while it lasts with the ways that
/// were searched for: those who weigh the routes alike share them, and so does one who still weighs them as they did. Only a
/// change in which hunters a faction believes are near makes its characters' ways be searched for anew.
/// </summary>
internal sealed class RoutesWeighed(Map map, WorkCounter work)
{
    private readonly List<Weighing> _weighings = [];

    /// <summary>The costs of a character with no caution or route preferences: each route's travel days.</summary>
    public RouteCosts TravelDaysAlone { get; } = new(map, work);

    /// <summary>The costs to <paramref name="who"/>, of <paramref name="faction"/>, who believes <paramref name="hunters"/> are near.</summary>
    public RouteCosts WeighedBy(Character who, string? faction, List<(int Spot, int Hunters)> hunters)
    {
        var weighing = _weighings.Find(w => w.IsOf(who));
        if (weighing is null)
        {
            var factors = who.RoutePreferences.ToDictionary(p => p.Route, p => p.Factor, StringComparer.Ordinal);
            decimal[] costs = [.. map.Routes.Select(route =>
                (route.TravelDays * factors.GetValueOrDefault(route.Id, 1m)) + (who.Caution.DangerWeight * (decimal)route.Danger))];
            _weighings.Add(weighing = new Weighing(who.Caution.DangerWeight, who.RoutePreferences, costs, new RouteCosts(map, work, costs), []));
        }

        if (hunters.Count == 0 || faction is null)
        {
            return weighing.Undisturbed;
        }

        if (!weighing.WithHunters.TryGetValue(faction, out var latest) || !latest.AreWith(who.Caution.HunterWeight, hunters))
        {
            weighing.WithHunters[faction] = latest = new RouteCosts(map, work, weighing.Costs, who.Caution.HunterWeight, hunters);
        }

        return latest;
    }

    /// <summary>What the routes cost all those with the same danger weight and route preferences.</summary>
    /// <param name="Costs">What each route costs them in the map's order, without the hunters near it.</param>
    /// <param name="Undisturbed">The costs while no hunters are near.</param>
    /// <param name="WithHunters">By faction, the costs with the hunters its characters last believed near.</param>
    private sealed record Weighing(
        decimal DangerWeight,
        IReadOnlyList<RoutePreference> Preferences,
        decimal[] Costs,
        RouteCosts Undisturbed,
        Dictionary<string, RouteCosts> WithHunters)
    {
        public bool IsOf(Character who) => who.Caution.DangerWeight == DangerWeight && who.RoutePreferences.SequenceEqual(Preferences);
    }
}
