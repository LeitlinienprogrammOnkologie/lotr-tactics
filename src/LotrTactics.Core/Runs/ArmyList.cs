using System.Collections;
using LotrTactics.Core.Armies;
using LotrTactics.Core.Characters;
using LotrTactics.Core.Maps;

namespace LotrTactics.Core.Runs;

/// <summary>
/// A run's armies as they stand, in their order. Like the companies (<see cref="CompanyList"/>), the one wanted is found by
/// its id, its leader or the place it stands at without going through the others.
/// </summary>
/// <param name="map">The map they stand on, for the order of its places.</param>
/// <param name="work">Counts the armies looked at, to file them and to find those wanted.</param>
internal sealed class ArmyList(IEnumerable<Army> armies, Map map, WorkCounter work) : IReadOnlyList<Army>
{
    private readonly List<Army> _armies = [.. armies];
    private readonly Dictionary<string, int> _byId = new(StringComparer.Ordinal);
    private readonly Chains _byLeader = new();
    private readonly Chains _byPlace = new();
    private bool _filed;
    private bool _placesFiled;
    private List<string> _places = [];

    public int Count => _armies.Count;

    /// <summary>
    /// The ids of the places where an army stands, in the map's order. The list stays as it is while the armies change.
    /// </summary>
    public IReadOnlyList<string> Places
    {
        get
        {
            FilePlaces();
            return _places;
        }
    }

    public Army this[int index]
    {
        get => _armies[index];
        set
        {
            var before = _armies[index];
            _filed &= string.Equals(before.Id, value.Id, StringComparison.Ordinal) && string.Equals(before.Leader, value.Leader, StringComparison.Ordinal);
            _placesFiled &= string.Equals(PlaceOf(before), PlaceOf(value), StringComparison.Ordinal);
            _armies[index] = value;
        }
    }

    public void Add(Army army)
    {
        _armies.Add(army);
        _filed = _placesFiled = false;
    }

    public void RemoveAt(int index)
    {
        _armies.RemoveAt(index);
        _filed = _placesFiled = false;
    }

    /// <summary>The index of the army with the id <paramref name="id"/>, or -1 if it is gone from the run.</summary>
    public int IndexWithId(string id)
    {
        File();
        work.LookedAtOne();
        return _byId.TryGetValue(id, out int index) ? index : -1;
    }

    /// <summary>The army with the id <paramref name="id"/>, which must not be gone from the run.</summary>
    public Army WithId(string id) =>
        IndexWithId(id) is var i and >= 0 ? _armies[i] : throw new InvalidOperationException($"There is no army '{id}'.");

    /// <summary>The armies that stand at <paramref name="place"/>, in their order.</summary>
    public IEnumerable<Army> At(string place)
    {
        FilePlaces();
        for (int i = _byPlace.First(place); i != Chains.End; i = _byPlace.After(i))
        {
            work.LookedAtOne();
            yield return _armies[i];
        }
    }

    /// <summary>The last of the armies with a leader in <paramref name="company"/> who can lead it, or null if there is none.</summary>
    public Army? LastLedFrom(Company company, Func<Army, bool> canBeLed)
    {
        File();
        int last = Chains.End;
        foreach (string member in company.Members)
        {
            for (int i = _byLeader.First(member); i > last; i = _byLeader.After(i))
            {
                work.LookedAtOne();
                if (canBeLed(_armies[i]))
                {
                    last = i;
                }
            }
        }

        return last == Chains.End ? null : _armies[last];
    }

    public List<Army>.Enumerator GetEnumerator() => _armies.GetEnumerator();

    IEnumerator<Army> IEnumerable<Army>.GetEnumerator() => GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    /// <summary>Files the armies under their ids, and under their leaders from the last to the first, if they have changed since.</summary>
    private void File()
    {
        if (_filed)
        {
            return;
        }

        _byId.Clear();
        _byLeader.Clear(_armies.Count);
        for (int i = 0; i < _armies.Count; i++)
        {
            work.LookedAtOne();
            _byId.TryAdd(_armies[i].Id, i);
            if (_armies[i].Leader is { } leader)
            {
                _byLeader.Add(leader, i);
            }
        }

        _filed = true;
    }

    /// <summary>Files the armies under the places they stand at, if one has come or gone since.</summary>
    private void FilePlaces()
    {
        if (_placesFiled)
        {
            return;
        }

        _byPlace.Clear(_armies.Count);
        _places = [];
        for (int i = _armies.Count - 1; i >= 0; i--)
        {
            work.LookedAtOne();
            if (PlaceOf(_armies[i]) is { } place)
            {
                if (_byPlace.First(place) == Chains.End)
                {
                    _places.Add(place);
                }

                _byPlace.Add(place, i);
            }
        }

        _places.Sort((a, b) => map.IndexOfPlace(a).CompareTo(map.IndexOfPlace(b)));
        _placesFiled = true;
    }

    private static string? PlaceOf(Army army) => army.Position is AtPlace at ? at.Place : null;
}
