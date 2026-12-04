namespace LotrTactics.Core.Maps;

/// <summary>
/// A search of a map for the cheapest ways to one place, the destination, for someone to whom each route costs something of
/// their own. It finds the cheapest ways from the nearest places first, and goes no further than it is asked about: asked
/// about a place further off, it goes on from where it was.
/// </summary>
internal sealed class CheapestWays : CostsFromPlaces
{
    /// <summary>What the route with an index costs, from the place with one index to that with another.</summary>
    internal delegate decimal RouteCost(int route, int from, int to);

    private readonly Map _map;
    private readonly RouteCost _costOf;
    private readonly WorkCounter _work;
    private readonly decimal[] _costs;
    private readonly bool[] _found;
    private readonly (int Route, int Place)[] _next;
    private readonly PriorityQueue<int, decimal> _frontier = new();

    /// <param name="to">The destination's index in the map's order.</param>
    /// <param name="costOf">What a route costs, the same both ways and never below 0.</param>
    /// <param name="work">Counts the search, for the run it is made for.</param>
    public CheapestWays(Map map, int to, RouteCost costOf, WorkCounter work)
    {
        _map = map;
        _costOf = costOf;
        _work = work;
        _costs = new decimal[map.Places.Count];
        Array.Fill(_costs, CostsToPlace.Unreachable);
        _found = new bool[map.Places.Count];
        _next = new (int, int)[map.Places.Count];
        Array.Fill(_next, (-1, -1));
        _costs[to] = 0;
        _frontier.Enqueue(to, 0);
        work.SearchedPaths();
    }

    /// <summary>
    /// What getting to the destination from the place with the index <paramref name="place"/> costs, or
    /// <see cref="CostsToPlace.Unreachable"/> if no way joins them.
    /// </summary>
    public override decimal From(int place)
    {
        while (!_found[place] && _frontier.TryDequeue(out int here, out decimal soFar))
        {
            if (_found[here])
            {
                continue;   // a cheaper way from here was found, and gone on from, before
            }

            _found[here] = true;
            _work.ReachedPlace();
            foreach (var (route, there) in _map.WaysFrom(here))
            {
                if (_found[there])
                {
                    continue;
                }

                decimal viaHere = soFar + _costOf(route, here, there);
                if (_costs[there] < 0 || viaHere < _costs[there])
                {
                    _costs[there] = viaHere;
                    _next[there] = (route, here);
                    _frontier.Enqueue(there, viaHere);
                }
            }
        }

        return _costs[place];
    }

    /// <summary>
    /// The first route of the cheapest way from the place with the index <paramref name="place"/>, which <see cref="From"/> has
    /// been asked about, and the place it leads to, both by index, or both -1 if it is the destination or no way joins them.
    /// </summary>
    public (int Route, int Place) Next(int place) => _next[place];
}
