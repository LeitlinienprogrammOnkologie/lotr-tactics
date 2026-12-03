namespace LotrTactics.Core.Maps;

/// <summary>
/// Files those who move on a map, by their indexes in a list, under the spot each is at: a place, or a route. Those at a spot
/// are chained in the order of their indexes, so that they are found without looking at anyone elsewhere, and one who moves
/// on is filed anew without the others.
/// </summary>
internal sealed class Spots
{
    /// <summary>The index that ends a chain.</summary>
    public const int NoOne = -1;

    private readonly Map _map;
    private readonly int[] _first;
    private int[] _next = [];
    private int[] _spots = [];

    public Spots(Map map)
    {
        _map = map;
        _first = new int[map.Places.Count + map.Routes.Count];
        Array.Fill(_first, NoOne);
    }

    /// <summary>The spot of a place or a route, by its index in the map's order.</summary>
    public int OfRoute(int route) => _map.Places.Count + route;

    /// <summary>The spot <paramref name="position"/> is at. A place's is its index in the map's order.</summary>
    /// <exception cref="KeyNotFoundException">The map has no such place or route.</exception>
    public int Of(Position position) =>
        position switch
        {
            AtPlace at => _map.IndexOfPlace(at.Place),
            OnRoute on => OfRoute(_map.IndexOfRoute(on.Route)),
            _ => throw new NotSupportedException($"No one at a {position.GetType().Name} can be found yet."),
        };

    /// <summary>Whether <paramref name="one"/> and <paramref name="other"/> are at the same place or on the same route.</summary>
    public static bool AreSame(Position one, Position other) =>
        ReferenceEquals(one, other)
        || (one, other) switch
        {
            (AtPlace a, AtPlace b) => string.Equals(a.Place, b.Place, StringComparison.Ordinal),
            (OnRoute a, OnRoute b) => string.Equals(a.Route, b.Route, StringComparison.Ordinal),
            _ => false,
        };

    /// <summary>Makes room for the first <paramref name="count"/> indexes, and files no one.</summary>
    public void Clear(int count)
    {
        Array.Fill(_first, NoOne);
        if (_next.Length < count)
        {
            _next = new int[count * 2];
            _spots = new int[count * 2];
        }
    }

    /// <summary>Files the one with <paramref name="index"/> at <paramref name="position"/>, before everyone filed there already.</summary>
    public void AddFirst(int index, Position position)
    {
        int spot = Of(position);
        _spots[index] = spot;
        _next[index] = _first[spot];
        _first[spot] = index;
    }

    /// <summary>Files the one with <paramref name="index"/>, who is filed already, at <paramref name="position"/> instead.</summary>
    /// <param name="work">Counts those looked at on the way to their place in the order.</param>
    public void Move(int index, Position position, WorkCounter work)
    {
        ref int from = ref _first[_spots[index]];
        while (from != index)
        {
            work.LookedAtOne();
            from = ref _next[from];
        }

        from = _next[index];
        int spot = Of(position);
        _spots[index] = spot;
        ref int to = ref _first[spot];
        while (to != NoOne && to < index)
        {
            work.LookedAtOne();
            to = ref _next[to];
        }

        _next[index] = to;
        to = index;
    }

    /// <summary>The first of those at <paramref name="spot"/>, or <see cref="NoOne"/>.</summary>
    public int First(int spot) => _first[spot];

    /// <summary>The next after <paramref name="index"/> at the same spot, or <see cref="NoOne"/>.</summary>
    public int After(int index) => _next[index];
}
