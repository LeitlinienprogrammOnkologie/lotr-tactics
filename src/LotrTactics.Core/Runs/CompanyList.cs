using System.Collections;
using LotrTactics.Core.Characters;
using LotrTactics.Core.Maps;

namespace LotrTactics.Core.Runs;

/// <summary>
/// A run's companies as they stand, in their order. The one wanted is found by its id, by a member or by where it is without
/// going through the others: the companies are filed under these. One that comes, goes, moves on or gets other members is
/// filed anew alone, but all are filed anew by where they are once one has gone.
/// </summary>
/// <param name="map">The map they are on.</param>
/// <param name="work">Counts the companies looked at, to file them and to find those wanted.</param>
internal sealed class CompanyList(IEnumerable<Company> companies, Map map, WorkCounter work) : IReadOnlyList<Company>
{
    private readonly List<Company> _companies = [.. companies];

    /// <summary>The number each was given as it came, in their order, which is always from the lowest to the highest.</summary>
    private readonly List<int> _numbers = [];
    private int _nextNumber;

    /// <summary>The number of the company with each id, and of the one each character is in, once someone has asked.</summary>
    private readonly Dictionary<string, int> _byId = new(StringComparer.Ordinal);
    private readonly Dictionary<string, int> _byMember = new(StringComparer.Ordinal);
    private readonly Spots _spots = new(map);
    private bool _filed;
    private bool _spotsFiled;
    private List<string>? _ids;

    public int Count => _companies.Count;

    /// <summary>
    /// Their ids, in their order. The list stays as it is while the companies change: it is the same one for as long as none
    /// comes or goes.
    /// </summary>
    public IReadOnlyList<string> Ids => _ids ??= _companies.ConvertAll(c => c.Id);

    /// <summary>How many have gone so far, having lost their last member. As long as none goes, each keeps its index.</summary>
    public int Gone { get; private set; }

    /// <summary>
    /// How often a company has come or gone, or one in the run got other members, so far. As long as it stays the same, each
    /// company keeps its index, and everyone their company.
    /// </summary>
    public int MemberChanges { get; private set; }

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

            bool hasItsId = string.Equals(before.Id, value.Id, StringComparison.Ordinal);
            if (!hasItsId)
            {
                _ids = null;
            }

            if (!hasItsId || !ReferenceEquals(before.Members, value.Members))
            {
                MemberChanges++;
                if (_filed)
                {
                    TakeOut(before, _numbers[index]);
                    File(value, _numbers[index]);
                }
            }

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
        MemberChanges++;
        _ids = null;
        if (_filed)
        {
            _numbers.Add(_nextNumber);
            File(company, _nextNumber++);
        }

        if (_spotsFiled)
        {
            _spots.AddLast(_companies.Count - 1, company.Position, work);
        }
    }

    public void RemoveAt(int index)
    {
        if (_filed)
        {
            TakeOut(_companies[index], _numbers[index]);
            _numbers.RemoveAt(index);
        }

        _companies.RemoveAt(index);
        Gone++;
        MemberChanges++;
        _ids = null;
        _spotsFiled = false;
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

    /// <summary>As <see cref="WithId(string)"/>, without searching for it if it is at <paramref name="likely"/>.</summary>
    public Company? WithId(string id, int likely) =>
        IndexWithId(id, likely) is var i and >= 0 ? _companies[i] : null;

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
            for (_nextNumber = 0; _nextNumber < _companies.Count; _nextNumber++)
            {
                _numbers.Add(_nextNumber);
            }

            for (int i = _companies.Count - 1; i >= 0; i--)
            {
                File(_companies[i], i);
            }

            _filed = true;
        }

        work.LookedAtOne();
        return filed.TryGetValue(id, out int number) ? IndexOf(number) : -1;
    }

    private void File(Company company, int number)
    {
        work.LookedAtOne();
        _byId[company.Id] = number;
        for (int i = 0; i < company.Members.Count; i++)
        {
            _byMember[company.Members[i]] = number;
        }
    }

    /// <summary>Takes out what is filed of <paramref name="company"/>, but for a member who is filed in another by now.</summary>
    private void TakeOut(Company company, int number)
    {
        work.LookedAtOne();
        _byId.Remove(company.Id);
        for (int i = 0; i < company.Members.Count; i++)
        {
            if (_byMember.TryGetValue(company.Members[i], out int latest) && latest == number)
            {
                _byMember.Remove(company.Members[i]);
            }
        }
    }

    /// <summary>The index of the company with <paramref name="number"/>, which is the number itself until one has gone.</summary>
    private int IndexOf(int number) =>
        number < _numbers.Count && _numbers[number] == number ? number : _numbers.BinarySearch(number);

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
