namespace LotrTactics.Core.Maps;

/// <summary>A named location on the map.</summary>
/// <param name="Description">What the place is, for a viewer to show; null if the map gives none.</param>
public sealed record Place(string Id, string Name, string? Description = null);

/// <summary>
/// A way between two places, travelled in either direction. A company spends <paramref name="TravelDays"/> days of
/// travel to cover it, which may be a fraction. <paramref name="Terrain"/> is a name from the map's own vocabulary,
/// such as "road" or "forest", and <paramref name="Danger"/> is 0 for a safe route and higher for a riskier one.
/// </summary>
public sealed record Route(string Id, string PlaceA, string PlaceB, decimal TravelDays, string Terrain, double Danger)
{
    /// <summary>Whether <paramref name="place"/> is one of the route's two ends.</summary>
    public bool Joins(string place) =>
        string.Equals(place, PlaceA, StringComparison.Ordinal) || string.Equals(place, PlaceB, StringComparison.Ordinal);

    /// <summary>The end of the route that is not <paramref name="place"/>.</summary>
    /// <exception cref="ArgumentException"><paramref name="place"/> is not an end of this route.</exception>
    public string OtherEnd(string place) =>
        string.Equals(place, PlaceA, StringComparison.Ordinal) ? PlaceB
        : string.Equals(place, PlaceB, StringComparison.Ordinal) ? PlaceA
        : throw new ArgumentException($"The route '{Id}' does not lead to or from '{place}'.", nameof(place));
}

/// <summary>
/// The network of places and routes that scenarios share (design §5). The engine knows no place of its own: every
/// place and route comes from map data (ADR-0005). Places and routes keep the order the data lists them in, which
/// is the order every decision considers them in.
/// </summary>
public sealed class Map
{
    private readonly Dictionary<string, Place> _places = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Route> _routes = new(StringComparer.Ordinal);
    private readonly Dictionary<string, List<Route>> _routesFrom = new(StringComparer.Ordinal);

    /// <exception cref="ArgumentException">
    /// An id is empty or used twice, a route leads to a place the map lacks or back to where it starts, or a route's
    /// travel days, terrain or danger are out of range.
    /// </exception>
    public Map(string name, IReadOnlyList<Place> places, IReadOnlyList<Route> routes)
    {
        ArgumentNullException.ThrowIfNull(places);
        ArgumentNullException.ThrowIfNull(routes);

        Name = name;
        Places = places;
        Routes = routes;

        for (int i = 0; i < places.Count; i++)
        {
            var place = places[i];
            if (UniqueIds.Problem(place.Id, $"places[{i}]", id => _places.TryAdd(id, place)) is { } problem)
            {
                throw new ArgumentException(problem, nameof(places));
            }

            _routesFrom.Add(place.Id, []);
        }

        for (int i = 0; i < routes.Count; i++)
        {
            var route = routes[i];
            string where = $"routes[{i}]";
            if (UniqueIds.Problem(route.Id, where, id => _routes.TryAdd(id, route)) is { } problem)
            {
                throw new ArgumentException(problem, nameof(routes));
            }

            foreach (string end in new[] { route.PlaceA, route.PlaceB })
            {
                if (!_places.ContainsKey(end))
                {
                    throw new ArgumentException($"{where} leads to '{end}', which is not a place on the map.", nameof(routes));
                }
            }

            if (string.Equals(route.PlaceA, route.PlaceB, StringComparison.Ordinal))
            {
                throw new ArgumentException($"{where} leads from '{route.PlaceA}' back to itself.", nameof(routes));
            }

            if (route.TravelDays <= 0)
            {
                throw new ArgumentException($"{where}.travelDays must be more than 0, but is {route.TravelDays}.", nameof(routes));
            }

            if (string.IsNullOrWhiteSpace(route.Terrain))
            {
                throw new ArgumentException($"{where}.terrain must be present.", nameof(routes));
            }

            if (!(route.Danger >= 0))
            {
                throw new ArgumentException($"{where}.danger must be 0 or more, but is {route.Danger}.", nameof(routes));
            }

            _routesFrom[route.PlaceA].Add(route);
            _routesFrom[route.PlaceB].Add(route);
        }
    }

    /// <summary>A map with no places, for scenarios that need none.</summary>
    public static Map Empty { get; } = new("No map", [], []);

    public string Name { get; }

    public IReadOnlyList<Place> Places { get; }

    public IReadOnlyList<Route> Routes { get; }

    public bool HasPlace(string id) => _places.ContainsKey(id);

    /// <exception cref="KeyNotFoundException">The map has no place with this id.</exception>
    public Place Place(string id) =>
        _places.TryGetValue(id, out var place) ? place : throw new KeyNotFoundException($"The map has no place '{id}'.");

    /// <exception cref="KeyNotFoundException">The map has no route with this id.</exception>
    public Route Route(string id) =>
        _routes.TryGetValue(id, out var route) ? route : throw new KeyNotFoundException($"The map has no route '{id}'.");

    /// <summary>The routes that lead from <paramref name="place"/>, in the order the map lists them.</summary>
    /// <exception cref="KeyNotFoundException">The map has no place with this id.</exception>
    public IReadOnlyList<Route> RoutesFrom(string place) =>
        _routesFrom.TryGetValue(place, out var routes) ? routes : throw new KeyNotFoundException($"The map has no place '{place}'.");

    /// <summary>
    /// The fewest travel days from each place to <paramref name="place"/> along the map's routes. Places from which
    /// <paramref name="place"/> cannot be reached are left out.
    /// </summary>
    /// <exception cref="KeyNotFoundException">The map has no place with this id.</exception>
    public IReadOnlyDictionary<string, decimal> TravelDaysTo(string place) => TravelDaysTo(place, new WorkCounter());

    /// <summary>As <see cref="TravelDaysTo(string)"/>, for a run whose work <paramref name="work"/> counts.</summary>
    /// <exception cref="KeyNotFoundException">The map has no place with this id.</exception>
    internal IReadOnlyDictionary<string, decimal> TravelDaysTo(string place, WorkCounter work) => CostsTo(place, route => route.TravelDays, work);

    /// <summary>
    /// The least cost of getting from each place to <paramref name="place"/> along the map's routes, where taking a
    /// route costs <paramref name="routeCost"/> of it, which must be 0 or more. Places from which
    /// <paramref name="place"/> cannot be reached are left out.
    /// </summary>
    /// <param name="work">Counts the search, for the run it is made for. The map keeps no count: runs share it.</param>
    /// <exception cref="KeyNotFoundException">The map has no place with this id.</exception>
    internal IReadOnlyDictionary<string, decimal> CostsTo(string place, Func<Route, decimal> routeCost, WorkCounter work)
    {
        var costs = new Dictionary<string, decimal>(StringComparer.Ordinal) { [place] = 0 };
        var done = new HashSet<string>(StringComparer.Ordinal);
        var frontier = new PriorityQueue<string, decimal>();
        frontier.Enqueue(place, 0);
        while (frontier.TryDequeue(out string? here, out decimal soFar))
        {
            if (!done.Add(here))
            {
                continue;
            }

            foreach (var route in RoutesFrom(here))
            {
                string there = route.OtherEnd(here);
                decimal viaHere = soFar + routeCost(route);
                if (!costs.TryGetValue(there, out decimal known) || viaHere < known)
                {
                    costs[there] = viaHere;
                    frontier.Enqueue(there, viaHere);
                }
            }
        }

        work.SearchedPaths(costs.Count);
        return costs;
    }
}
