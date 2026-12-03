using System.Collections;
using LotrTactics.Core.Characters;
using LotrTactics.Core.Maps;

namespace LotrTactics.Core.Runs;

/// <summary>
/// A run's companies as they stand, in their order. The one wanted is found by its id, by a member or by where it is without
/// going through the others: the companies are filed under these. One that moves on is filed anew alone, and all of them
/// are when someone asks after one has come or gone or its members have changed, which is seldom.
/// </summary>
/// <param name="map">The map they are on.</param>
/// <param name="work">Counts the companies looked at, to file them and to find those wanted.</param>
internal sealed class CompanyList(IEnumerable<Company> companies, Map map, WorkCounter work) : IReadOnlyList<Company>
{
    private readonly List<Company> _companies = [.. companies];
    private readonly Dictionary<string, int> _byId = new(StringComparer.Ordinal);
    private readonly Dictionary<string, int> _byMember = new(StringComparer.Ordinal);
    private readonly Spots _spots = new(map);
    private bool _filed;
    private bool _spotsFiled;

    public int Count => _companies.Count;

    /// <summary>The spots the companies are at, by their indexes.</summary>
    public Spots Spots
    {
        get
        {
            FileSpots();
            return _spots;
        }
    }

    public Company this[int index]
    {
        get => _companies[index];
        set
        {
            var before = _companies[index];
            if (ReferenceEquals(before, value))
            {
                return;
            }

            _filed &= ReferenceEquals(before.Members, value.Members) && string.Equals(before.Id, value.Id, StringComparison.Ordinal);
            _companies[index] = value;
            if (_spotsFiled && !Spots.AreSame(before.Position, value.Position))
            {
                _spots.Move(index, value.Position, work);
            }
        }
    }

    public void Add(Company company)
    {
        _companies.Add(company);
        _filed = _spotsFiled = false;
    }

    public void RemoveAt(int index)
    {
        _companies.RemoveAt(index);
        _filed = _spotsFiled = false;
    }

    /// <summary>
    /// The index of the company <paramref name="character"/> is in, or -1 if they are in none: only the killed are in none.
    /// </summary>
    public int IndexOfCompanyOf(string character) => Find(_byMember, character);

    /// <summary>The company <paramref name="character"/> is in, or null if they are in none: only the killed are in none.</summary>
    public Company? CompanyOf(string character) =>
        IndexOfCompanyOf(character) is var i and >= 0 ? _companies[i] : null;

    /// <summary>The index of the company with the id <paramref name="id"/>, or -1 if it is gone, having lost its last member.</summary>
    public int IndexWithId(string id) => Find(_byId, id);

    /// <summary>As <see cref="IndexWithId(string)"/>, without searching for it if it is at <paramref name="likely"/>.</summary>
    public int IndexWithId(string id, int likely)
    {
        work.LookedAtOne();
        return likely < _companies.Count && ReferenceEquals(_companies[likely].Id, id) ? likely : IndexWithId(id);
    }

    /// <summary>The company with the id <paramref name="id"/>, or null if it is gone, having lost its last member.</summary>
    public Company? WithId(string id) =>
        IndexWithId(id) is var i and >= 0 ? _companies[i] : null;

    /// <summary>The companies that stand at <paramref name="place"/>, in their order.</summary>
    public AtSpot<Company> At(string place) => new(_companies, Spots, map.IndexOfPlace(place), work);

    /// <summary>
    /// The companies no more than <paramref name="days"/> travel days from <paramref name="position"/>
    /// (<see cref="MapDistances.TravelDaysBetween"/>), in their order.
    /// </summary>
    public List<Company> Within(decimal days, Position position)
    {
        FileSpots();
        var indexes = new SortedSet<int>();
        if (position is OnRoute on)
        {
            AddOn(map.SpotOf(on));
        }

        // Whoever is near enough is at a place near enough, or on a route from one.
        Span<(int Place, decimal Days)> ends = stackalloc (int, decimal)[MapDistances.MostEnds];
        foreach (var (end, toEnd) in ends[..map.EndsOf(position, ends)])
        {
            var daysToEnd = map.DaysTo(end);
            foreach (int place in map.NearestTo(end))
            {
                if (toEnd + daysToEnd.From(place) > days)
                {
                    break;
                }

                AddOn(place);
                foreach (var (route, _) in map.WaysFrom(place))
                {
                    AddOn(map.SpotOfRoute(route));
                }
            }
        }

        return [.. indexes.Select(i => _companies[i])];

        void AddOn(int spot)
        {
            for (int i = _spots.First(spot); i != Spots.NoOne; i = _spots.After(i))
            {
                work.LookedAtOne();
                if (map.TravelDaysBetween(_companies[i].Position, position) <= days)
                {
                    indexes.Add(i);
                }
            }
        }
    }

    public List<Company>.Enumerator GetEnumerator() => _companies.GetEnumerator();

    IEnumerator<Company> IEnumerable<Company>.GetEnumerator() => GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    private int Find(Dictionary<string, int> filed, string id)
    {
        if (!_filed)
        {
            _byId.Clear();
            _byMember.Clear();
            for (int i = _companies.Count - 1; i >= 0; i--)
            {
                work.LookedAtOne();
                _byId[_companies[i].Id] = i;
                foreach (string member in _companies[i].Members)
                {
                    _byMember[member] = i;
                }
            }

            _filed = true;
        }

        work.LookedAtOne();
        return filed.TryGetValue(id, out int found) ? found : -1;
    }

    private void FileSpots()
    {
        if (_spotsFiled)
        {
            return;
        }

        _spots.Clear(_companies.Count);
        for (int i = _companies.Count - 1; i >= 0; i--)
        {
            work.LookedAtOne();
            _spots.AddFirst(i, _companies[i].Position);
        }

        _spotsFiled = true;
    }
}
