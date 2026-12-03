using System.Collections;
using LotrTactics.Core.Characters;
using LotrTactics.Core.Maps;

namespace LotrTactics.Core.Runs;

/// <summary>
/// A run's companies as they stand, in their order. The one wanted is found by its id, by a member or by the place it stands
/// at without going through the others: the companies are filed under these, and filed anew when someone asks after they have
/// changed in a way that matters, which is seldom for ids and members.
/// </summary>
/// <param name="work">Counts the companies looked at, to file them and to find those wanted.</param>
internal sealed class CompanyList(IEnumerable<Company> companies, WorkCounter work) : IReadOnlyList<Company>
{
    private readonly List<Company> _companies = [.. companies];
    private readonly Dictionary<string, int> _byId = new(StringComparer.Ordinal);
    private readonly Dictionary<string, int> _byMember = new(StringComparer.Ordinal);
    private readonly Chains _byPlace = new();
    private bool _filed;
    private bool _placesFiled;

    public int Count => _companies.Count;

    public Company this[int index]
    {
        get => _companies[index];
        set
        {
            var before = _companies[index];
            _filed &= ReferenceEquals(before.Members, value.Members) && string.Equals(before.Id, value.Id, StringComparison.Ordinal);
            _placesFiled &= string.Equals(PlaceOf(before), PlaceOf(value), StringComparison.Ordinal);
            _companies[index] = value;
        }
    }

    public void Add(Company company)
    {
        _companies.Add(company);
        _filed = _placesFiled = false;
    }

    public void RemoveAt(int index)
    {
        _companies.RemoveAt(index);
        _filed = _placesFiled = false;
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

    /// <summary>The company with the id <paramref name="id"/>, or null if it is gone, having lost its last member.</summary>
    public Company? WithId(string id) =>
        IndexWithId(id) is var i and >= 0 ? _companies[i] : null;

    /// <summary>The companies that stand at <paramref name="place"/>, in their order.</summary>
    public IEnumerable<Company> At(string place)
    {
        if (!_placesFiled)
        {
            _byPlace.Clear(_companies.Count);
            for (int i = _companies.Count - 1; i >= 0; i--)
            {
                work.LookedAtOne();
                if (PlaceOf(_companies[i]) is { } at)
                {
                    _byPlace.Add(at, i);
                }
            }

            _placesFiled = true;
        }

        for (int i = _byPlace.First(place); i != Chains.End; i = _byPlace.After(i))
        {
            work.LookedAtOne();
            yield return _companies[i];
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

    private static string? PlaceOf(Company company) => company.Position is AtPlace at ? at.Place : null;
}
