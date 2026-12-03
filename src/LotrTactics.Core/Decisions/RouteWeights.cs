using LotrTactics.Core.Characters;
using LotrTactics.Core.Maps;

namespace LotrTactics.Core.Decisions;

/// <summary>
/// What the routes of a map cost all those with the same danger weight and route preferences as long as no hunters are near
/// them (<see cref="RouteCosts"/>), and the cheapest ways then.
/// </summary>
/// <remarks>
/// The cheapest ways to a place are worked out the first time anyone asks, and read from then on, as the map's travel days are
/// (<see cref="Map"/>). They are a pure function of the scenario, so they are the same whoever asks first, even two threads at
/// once, and no run counts them as its work, or its counts would depend on which runs came before it.
/// </remarks>
internal sealed class RouteWeights
{
    private readonly Map _map;
    private readonly decimal _dangerWeight;
    private readonly IReadOnlyList<RoutePreference> _preferences;
    private readonly UndisturbedWays?[] _waysTo;

    /// <summary>Those of <paramref name="who"/>.</summary>
    public RouteWeights(Map map, Character who)
    {
        _map = map;
        _dangerWeight = who.Caution.DangerWeight;
        _preferences = who.RoutePreferences;
        _waysTo = new UndisturbedWays?[map.Places.Count];
        var factors = _preferences.ToDictionary(p => p.Route, p => p.Factor, StringComparer.Ordinal);
        Costs = [.. map.Routes.Select(route =>
            (route.TravelDays * factors.GetValueOrDefault(route.Id, 1m)) + (_dangerWeight * (decimal)route.Danger))];
    }

    /// <summary>What each route costs them, in the map's order.</summary>
    public decimal[] Costs { get; }

    /// <summary>Whether <paramref name="who"/> weighs the routes so.</summary>
    public bool AreThoseOf(Character who) => who.Caution.DangerWeight == _dangerWeight && who.RoutePreferences.SequenceEqual(_preferences);

    /// <summary>The cheapest ways to the place with the index <paramref name="place"/> in the map's order.</summary>
    public UndisturbedWays To(int place)
    {
        if (Volatile.Read(ref _waysTo[place]) is not { } ways)
        {
            ways = new UndisturbedWays(_map, place, Costs);
            Volatile.Write(ref _waysTo[place], ways);
        }

        return ways;
    }
}

/// <summary>The cheapest ways to one place, the destination, from every other, with no hunters near them.</summary>
internal sealed class UndisturbedWays
{
    private readonly Map _map;

    /// <summary>For each place, by index, the first route of its way and the place that leads to, as <see cref="CheapestWays.Next"/> gives them.</summary>
    private readonly (int Route, int Place)[] _next;

    /// <param name="to">The destination's index in the map's order.</param>
    /// <param name="routeCosts">What each route costs, in the map's order.</param>
    public UndisturbedWays(Map map, int to, decimal[] routeCosts)
    {
        _map = map;
        _next = new (int, int)[map.Places.Count];
        Costs = new decimal[map.Places.Count];
        var search = new CheapestWays(map, to, (route, _, _) => routeCosts[route], new WorkCounter());
        for (int place = 0; place < Costs.Length; place++)
        {
            Costs[place] = search.From(place);
            _next[place] = search.Next(place);
        }
    }

    /// <summary>The cost from each place, in the map's order, or <see cref="CostsToPlace.Unreachable"/>.</summary>
    public decimal[] Costs { get; }

    /// <summary>
    /// Whether none of <paramref name="hunters"/> are near a route of the way from the place with the index
    /// <paramref name="place"/>. If so, it is the cheapest way however many there are elsewhere, since hunters only add to a
    /// route's cost.
    /// </summary>
    public bool IsClearOf(List<(int Spot, int Hunters)> hunters, int place)
    {
        int here = place;
        while (_next[here] is { Route: >= 0 } way)
        {
            int spot = _map.SpotOfRoute(way.Route);
            foreach (var (at, _) in hunters)
            {
                if (at == spot || at == here || at == way.Place)
                {
                    return false;
                }
            }

            here = way.Place;
        }

        return true;
    }
}
