using System.Collections;
using LotrTactics.Core.Characters;
using LotrTactics.Core.Maps;

namespace LotrTactics.Core.Runs;

/// <summary>A run's companies as they stand, in their order, and how the one wanted is found among them.</summary>
/// <param name="work">Counts the companies looked at to find those wanted.</param>
internal sealed class CompanyList(IEnumerable<Company> companies, WorkCounter work) : IReadOnlyList<Company>
{
    private readonly List<Company> _companies = [.. companies];

    public int Count => _companies.Count;

    public Company this[int index]
    {
        get => _companies[index];
        set => _companies[index] = value;
    }

    public void Add(Company company) => _companies.Add(company);

    public void RemoveAt(int index) => _companies.RemoveAt(index);

    /// <summary>
    /// The index of the company <paramref name="character"/> is in, or -1 if they are in none: only the killed are in none.
    /// </summary>
    public int IndexOfCompanyOf(string character) =>
        _companies.FindIndex(c =>
        {
            work.LookedAtOne();
            return c.Has(character);
        });

    /// <summary>The company <paramref name="character"/> is in, or null if they are in none: only the killed are in none.</summary>
    public Company? CompanyOf(string character) =>
        IndexOfCompanyOf(character) is var i and >= 0 ? _companies[i] : null;

    /// <summary>The index of the company with the id <paramref name="id"/>, or -1 if it is gone, having lost its last member.</summary>
    public int IndexWithId(string id) =>
        _companies.FindIndex(c =>
        {
            work.LookedAtOne();
            return string.Equals(c.Id, id, StringComparison.Ordinal);
        });

    /// <summary>The company with the id <paramref name="id"/>, or null if it is gone, having lost its last member.</summary>
    public Company? WithId(string id) =>
        IndexWithId(id) is var i and >= 0 ? _companies[i] : null;

    /// <summary>The companies that stand at <paramref name="place"/>, in their order.</summary>
    public IEnumerable<Company> At(string place) =>
        _companies.Where(c =>
        {
            work.LookedAtOne();
            return c.Position is AtPlace at && string.Equals(at.Place, place, StringComparison.Ordinal);
        });

    public List<Company>.Enumerator GetEnumerator() => _companies.GetEnumerator();

    IEnumerator<Company> IEnumerable<Company>.GetEnumerator() => GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
