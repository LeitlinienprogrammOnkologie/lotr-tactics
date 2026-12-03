using System.Collections;
using LotrTactics.Core.Armies;
using LotrTactics.Core.Characters;
using LotrTactics.Core.Maps;

namespace LotrTactics.Core.Runs;

/// <summary>A run's armies as they stand, in their order, and how the one wanted is found among them.</summary>
/// <param name="work">Counts the armies looked at to find those wanted.</param>
internal sealed class ArmyList(IEnumerable<Army> armies, WorkCounter work) : IReadOnlyList<Army>
{
    private readonly List<Army> _armies = [.. armies];

    public int Count => _armies.Count;

    public Army this[int index]
    {
        get => _armies[index];
        set => _armies[index] = value;
    }

    public void Add(Army army) => _armies.Add(army);

    public void RemoveAt(int index) => _armies.RemoveAt(index);

    /// <summary>The index of the army with the id <paramref name="id"/>, or -1 if it is gone from the run.</summary>
    public int IndexWithId(string id) =>
        _armies.FindIndex(a =>
        {
            work.LookedAtOne();
            return string.Equals(a.Id, id, StringComparison.Ordinal);
        });

    /// <summary>The army with the id <paramref name="id"/>, which must not be gone from the run.</summary>
    public Army WithId(string id) =>
        IndexWithId(id) is var i and >= 0 ? _armies[i] : throw new InvalidOperationException($"There is no army '{id}'.");

    /// <summary>The armies that stand at <paramref name="place"/>, in their order.</summary>
    public IEnumerable<Army> At(string place) =>
        _armies.Where(a =>
        {
            work.LookedAtOne();
            return a.Position is AtPlace at && string.Equals(at.Place, place, StringComparison.Ordinal);
        });

    /// <summary>The last of the armies with a leader in <paramref name="company"/> who can lead it, or null if there is none.</summary>
    public Army? LastLedFrom(Company company, Func<Army, bool> canBeLed) =>
        _armies.FindLast(a =>
        {
            work.LookedAtOne();
            return canBeLed(a) && company.Has(a.Leader!);
        });

    public List<Army>.Enumerator GetEnumerator() => _armies.GetEnumerator();

    IEnumerator<Army> IEnumerable<Army>.GetEnumerator() => GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
