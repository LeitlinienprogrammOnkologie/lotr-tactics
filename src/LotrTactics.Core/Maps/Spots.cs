namespace LotrTactics.Core.Maps;

/// <summary>
/// Files those who move on a map, by their indexes in a list, under the spot each is at (<see cref="Map.SpotOf"/>): a place,
/// or a route. Those at a spot are chained in the order of their indexes, so that they are found without looking at anyone
/// elsewhere, and one who moves on is filed anew without the others.
/// </summary>
internal sealed class Spots
{
    /// <summary>The index that ends a chain.</summary>
    public const int NoOne = -1;

    private readonly Map _map;
    private readonly int[] _first;
    private readonly int[] _changes;
    private int[] _next = [];
    private int[] _spots = [];

    public Spots(Map map)
    {
        _map = map;
        _first = new int[map.Places.Count + map.Routes.Count];
        Array.Fill(_first, NoOne);
        _changes = new int[_first.Length];
    }

    /// <summary>Whether <paramref name="one"/> and <paramref name="other"/> are at the same place or on the same route.</summary>
    public static bool AreSame(Position one, Position other) =>
        ReferenceEquals(one, other)
        || (one, other) switch
        {
            (AtPlace a, AtPlace b) => string.Equals(a.Place, b.Place, StringComparison.Ordinal),
            (OnRoute a, OnRoute b) => string.Equals(a.Route, b.Route, StringComparison.Ordinal),
            _ => false,
        };

    /// <summary>Files everyone in <paramref name="all"/> anew, each by their index there, at the position <paramref name="positionOf"/> gives.</summary>
    /// <param name="work">Counts each one filed.</param>
    public void FileAnew<T>(IReadOnlyList<T> all, Func<T, Position> positionOf, WorkCounter work)
    {
        Clear(all.Count);
        for (int i = all.Count - 1; i >= 0; i--)
        {
            work.LookedAtOne();
            AddFirst(i, positionOf(all[i]));
        }
    }

    /// <summary>Files the one with <paramref name="index"/>, one more than the highest yet, at <paramref name="position"/>.</summary>
    /// <param name="work">Counts those looked at on the way to their place in the order.</param>
    public void AddLast(int index, Position position, WorkCounter work)
    {
        if (index == _next.Length)
        {
            Array.Resize(ref _next, (index * 2) + 1);
            Array.Resize(ref _spots, (index * 2) + 1);
        }

        File(index, _map.SpotOf(position), work);
    }

    /// <summary>Files the one with <paramref name="index"/>, who is filed already, at <paramref name="position"/> instead.</summary>
    /// <param name="work">Counts those looked at on the way to their place in the order.</param>
    public void Move(int index, Position position, WorkCounter work)
    {
        _changes[_spots[index]]++;
        ref int from = ref _first[_spots[index]];
        while (from != index)
        {
            work.LookedAtOne();
            from = ref _next[from];
        }

        from = _next[index];
        File(index, _map.SpotOf(position), work);
    }

    /// <summary>How often who is at <paramref name="spot"/> has changed so far. While it stays the same, so do they.</summary>
    public int ChangesAt(int spot) => _changes[spot];

    /// <summary>The spot of the one with <paramref name="index"/>.</summary>
    public int Of(int index) => _spots[index];

    /// <summary>The first of those at <paramref name="spot"/>, or <see cref="NoOne"/>.</summary>
    public int First(int spot) => _first[spot];

    /// <summary>The next after <paramref name="index"/> at the same spot, or <see cref="NoOne"/>.</summary>
    public int After(int index) => _next[index];

    /// <summary>Makes room for the first <paramref name="count"/> indexes, and files no one.</summary>
    private void Clear(int count)
    {
        Array.Fill(_first, NoOne);
        for (int spot = 0; spot < _changes.Length; spot++)
        {
            _changes[spot]++;
        }

        if (_next.Length < count)
        {
            _next = new int[count * 2];
            _spots = new int[count * 2];
        }
    }

    /// <summary>Files the one with <paramref name="index"/> at <paramref name="position"/>, before everyone filed there already.</summary>
    private void AddFirst(int index, Position position)
    {
        int spot = _map.SpotOf(position);
        _changes[spot]++;
        _spots[index] = spot;
        _next[index] = _first[spot];
        _first[spot] = index;
    }

    private void File(int index, int spot, WorkCounter work)
    {
        _spots[index] = spot;
        _changes[spot]++;
        ref int to = ref _first[spot];
        while (to != NoOne && to < index)
        {
            work.LookedAtOne();
            to = ref _next[to];
        }

        _next[index] = to;
        to = index;
    }
}
