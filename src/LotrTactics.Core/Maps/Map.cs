namespace LotrTactics.Core.Maps;

/// <summary>A named location on the map.</summary>
/// <param name="Description">What the place is, for a viewer to show; null if the map gives none.</param>
/// <param name="Region">The id of the region the place belongs to; null if the map declares no regions.</param>
/// <param name="Edge">
/// Whether this is an edge place, standing for a land beyond the theatre (design §5): an ordinary place, except that no
/// army can capture it.
/// </param>
public sealed record Place(string Id, string Name, string? Description = null, string? Region = null, bool Edge = false);

/// <summary>A named group of places on the map (design §5), such as a forest or a range of hills. Nothing in a run reads it yet.</summary>
public sealed record Region(string Id, string Name);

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
/// <remarks>
/// How many travel days it is to a place from every other is worked out once for a map, the first time anyone asks, and
/// read from then on. It is a pure function of the map, which never changes, so it is the same whoever asks first, even two
/// threads at once. No run counts it as its work, or a run's counts would depend on which runs came before it.
/// </remarks>
public sealed class Map
{
    private readonly Dictionary<string, Place> _places = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Route> _routes = new(StringComparer.Ordinal);
    private readonly Dictionary<string, List<Route>> _routesFrom = new(StringComparer.Ordinal);

    /// <summary>The index of each place in the order the map lists them.</summary>
    private readonly Dictionary<string, int> _placeIndexes = new(StringComparer.Ordinal);

    /// <summary>The index of each route in the order the map lists them.</summary>
    private readonly Dictionary<string, int> _routeIndexes = new(StringComparer.Ordinal);

    /// <summary>For each place, by index, the routes from it in the map's order, each with the place it leads to, by index.</summary>
    private readonly (int Route, int Place)[][] _waysFrom;

    /// <summary>The travel days of each route, in the map's order.</summary>
    private readonly decimal[] _travelDays;

    /// <summary>
    /// For each place, by index, the travel days to it from each place in the map's order, or
    /// <see cref="CostsToPlace.Unreachable"/>; null until someone asks (<see cref="DaysTo"/>).
    /// </summary>
    private readonly decimal[]?[] _daysTo;

    /// <summary>The indexes of the places with a way to each place, from the nearest, once they have been worked out.</summary>
    private readonly int[]?[] _nearestTo;

    /// <exception cref="ArgumentException">
    /// An id is empty or used twice, a place names no region though the map declares some, or one the map lacks, a route
    /// leads to a place the map lacks or back to where it starts, or a route's travel days, terrain or danger are out of
    /// range.
    /// </exception>
    /// <param name="regions">The regions the places are grouped into; null or empty if the map declares none.</param>
    public Map(string name, IReadOnlyList<Place> places, IReadOnlyList<Route> routes, IReadOnlyList<Region>? regions = null)
    {
        ArgumentNullException.ThrowIfNull(places);
        ArgumentNullException.ThrowIfNull(routes);

        Name = name;
        Places = places;
        Routes = routes;
        Regions = regions ?? [];

        var regionIds = new HashSet<string>(StringComparer.Ordinal);
        for (int i = 0; i < Regions.Count; i++)
        {
            if (UniqueIds.Problem(Regions[i].Id, $"regions[{i}]", regionIds.Add) is { } problem)
            {
                throw new ArgumentException(problem, nameof(regions));
            }
        }

        for (int i = 0; i < places.Count; i++)
        {
            var place = places[i];
            if (UniqueIds.Problem(place.Id, $"places[{i}]", id => _places.TryAdd(id, place)) is { } problem)
            {
                throw new ArgumentException(problem, nameof(places));
            }

            if (RegionProblem(place, regionIds) is { } regionProblem)
            {
                throw new ArgumentException($"places[{i}].region {regionProblem}.", nameof(places));
            }

            _routesFrom.Add(place.Id, []);
            _placeIndexes.Add(place.Id, i);
        }

        var waysFrom = places.Select(_ => new List<(int Route, int Place)>()).ToArray();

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
            _routeIndexes.Add(route.Id, i);
            var (a, b) = (_placeIndexes[route.PlaceA], _placeIndexes[route.PlaceB]);
            waysFrom[a].Add((i, b));
            waysFrom[b].Add((i, a));
        }

        _waysFrom = [.. waysFrom.Select(ways => ways.ToArray())];
        _travelDays = [.. routes.Select(r => r.TravelDays)];
        _daysTo = new decimal[places.Count][];
        _nearestTo = new int[places.Count][];
    }

    /// <summary>
    /// What is wrong with the region <paramref name="place"/> names, or null if nothing is: on a map with regions, every
    /// place names exactly one of them, and on a map without, none does.
    /// </summary>
    private string? RegionProblem(Place place, HashSet<string> regionIds) =>
        place.Region is not { } region ? Regions.Count > 0 ? "must be present, because the map declares regions" : null
        : Regions.Count == 0 ? $"names '{region}', but the map declares no regions"
        : !regionIds.Contains(region) ? $"names '{region}', which is not one of the map's regions ({string.Join(", ", Regions.Select(r => $"'{r.Id}'"))})"
        : null;

    /// <summary>A map with no places, for scenarios that need none.</summary>
    public static Map Empty { get; } = new("No map", [], []);

    public string Name { get; }

    public IReadOnlyList<Place> Places { get; }

    public IReadOnlyList<Route> Routes { get; }

    /// <summary>The regions the places are grouped into, in the order the data lists them; empty if the map declares none.</summary>
    public IReadOnlyList<Region> Regions { get; }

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
    public IReadOnlyDictionary<string, decimal> TravelDaysTo(string place)
    {
        var days = DaysTo(place);
        return Places.Where(p => days.From(p.Id) is not null).ToDictionary(p => p.Id, p => days.From(p.Id)!.Value, StringComparer.Ordinal);
    }

    /// <summary>
    /// The fewest days from each place to <paramref name="place"/> along the map's routes for someone who takes
    /// <paramref name="pace"/> days for each travel day, such as an army at its march pace (<see cref="Armies.Army.MarchPace"/>).
    /// </summary>
    /// <exception cref="KeyNotFoundException">The map has no place with this id.</exception>
    internal CostsToPlace DaysTo(string place, decimal pace = 1) => DaysTo(IndexOfPlace(place), pace);

    /// <summary>As <see cref="DaysTo(string, decimal)"/>, for the place with the index <paramref name="place"/> in the map's order.</summary>
    internal CostsToPlace DaysTo(int place, decimal pace = 1)
    {
        if (Volatile.Read(ref _daysTo[place]) is not { } days)
        {
            (days, _) = Search(place, _travelDays);
            Volatile.Write(ref _daysTo[place], days);
        }

        return new CostsToPlace(_placeIndexes, days, pace);
    }

    /// <summary>
    /// The places with a way to the one with the index <paramref name="place"/>, itself first, from the nearest to the
    /// furthest in travel days: their indexes in the map's order, which also decides between two as far.
    /// </summary>
    internal ReadOnlySpan<int> NearestTo(int place)
    {
        if (Volatile.Read(ref _nearestTo[place]) is not { } nearest)
        {
            var days = DaysTo(place);
            nearest = [.. Enumerable.Range(0, Places.Count).Where(p => days.From(p) is not null).OrderBy(p => days.From(p))];
            Volatile.Write(ref _nearestTo[place], nearest);
        }

        return nearest;
    }

    /// <summary>
    /// The least cost of getting from each place to <paramref name="place"/> along the map's routes, where taking a
    /// route costs <paramref name="routeCost"/> of it, which must be 0 or more.
    /// </summary>
    /// <param name="work">Counts the search, for the run it is made for. The map keeps no count: runs share it.</param>
    /// <exception cref="KeyNotFoundException">The map has no place with this id.</exception>
    internal CostsToPlace CostsTo(string place, Func<Route, decimal> routeCost, WorkCounter work)
    {
        var (costs, reached) = Search(IndexOfPlace(place), [.. Routes.Select(routeCost)]);
        work.SearchedPaths(reached);
        return new CostsToPlace(_placeIndexes, costs);
    }

    /// <summary>
    /// Finds the least cost of getting to the place <paramref name="to"/> from each place, in the map's order, with
    /// <see cref="CostsToPlace.Unreachable"/> where there is no way.
    /// </summary>
    /// <param name="routeCosts">What each route costs, in the map's order.</param>
    /// <returns>The costs, and how many places it can be reached from, itself among them.</returns>
    private (decimal[] Costs, int Reached) Search(int to, decimal[] routeCosts)
    {
        decimal[] costs = new decimal[Places.Count];
        Array.Fill(costs, CostsToPlace.Unreachable);
        costs[to] = 0;
        int reached = 1;
        var frontier = new PriorityQueue<int, decimal>();
        frontier.Enqueue(to, 0);
        while (frontier.TryDequeue(out int here, out decimal soFar))
        {
            if (soFar > costs[here])
            {
                continue;   // a cheaper way from here was found, and gone on from, before
            }

            foreach (var (route, there) in _waysFrom[here])
            {
                decimal viaHere = soFar + routeCosts[route];
                decimal known = costs[there];
                if (known < 0)
                {
                    reached++;
                }
                else if (viaHere >= known)
                {
                    continue;
                }

                costs[there] = viaHere;
                frontier.Enqueue(there, viaHere);
            }
        }

        return (costs, reached);
    }

    /// <summary>The index of <paramref name="place"/> in the order the map lists its places.</summary>
    /// <exception cref="KeyNotFoundException">The map has no place with this id.</exception>
    internal int IndexOfPlace(string place) =>
        _placeIndexes.TryGetValue(place, out int index) ? index : throw new KeyNotFoundException($"The map has no place '{place}'.");

    /// <summary>The ids in <paramref name="places"/>, each once, in the order the map lists its places.</summary>
    /// <exception cref="KeyNotFoundException">The map has no place with one of these ids.</exception>
    internal List<string> InOrder(IEnumerable<string> places) =>
        [.. places.Select(IndexOfPlace).Distinct().Order().Select(i => Places[i].Id)];

    /// <summary>The index of <paramref name="route"/> in the order the map lists its routes.</summary>
    /// <exception cref="KeyNotFoundException">The map has no route with this id.</exception>
    internal int IndexOfRoute(string route) =>
        _routeIndexes.TryGetValue(route, out int index) ? index : throw new KeyNotFoundException($"The map has no route '{route}'.");

    /// <summary>The routes from the place at index <paramref name="place"/>, in the map's order, each with the place it leads to, all by index.</summary>
    internal ReadOnlySpan<(int Route, int Place)> WaysFrom(int place) => _waysFrom[place];
}
