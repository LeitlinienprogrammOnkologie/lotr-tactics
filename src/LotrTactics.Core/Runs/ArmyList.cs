using System.Collections;
using LotrTactics.Core.Armies;
using LotrTactics.Core.Characters;
using LotrTactics.Core.Factions;
using LotrTactics.Core.Maps;

namespace LotrTactics.Core.Runs;

/// <summary>
/// A run's armies as they stand, in their order. Like the companies (<see cref="CompanyList"/>), the one wanted is found by
/// its id, its leader or the place it stands at without going through the others.
/// </summary>
/// <param name="map">The map they are on.</param>
/// <param name="sides">The side each army's faction is on.</param>
/// <param name="work">Counts the armies looked at, to file them and to find those wanted.</param>
internal sealed class ArmyList(IEnumerable<Army> armies, Map map, FactionDispositions sides, WorkCounter work) : IReadOnlyList<Army>
{
    private readonly List<Army> _armies = [.. armies];
    private readonly Dictionary<string, int> _byId = new(StringComparer.Ordinal);
    private readonly Chains _byLeader = new();
    private readonly Spots _spots = new(map);
    private bool _filed;
    private bool _spotsFiled;
    private List<int>? _places;

    /// <summary>The sides of the armies that stand at each place, by its index, as worked out since one came or went.</summary>
    private readonly IReadOnlyList<Side>?[] _sidesAt = new IReadOnlyList<Side>?[map.Places.Count];
    private List<int>? _contested;
    private int _sidesAsOf;

    public int Count => _armies.Count;

    /// <summary>How often an army with a leader has joined, or one in the run taken another leader, so far.</summary>
    public int LeadersTaken { get; private set; }

    /// <summary>
    /// How often an army has joined or gone, or one in the run taken or lost a leader or changed faction, so far. As long as it
    /// stays the same, each army keeps its index.
    /// </summary>
    public int LeaderChanges { get; private set; }

    /// <summary>The spots the armies are at, by their indexes.</summary>
    public Spots Spots
    {
        get
        {
            FileSpots();
            return _spots;
        }
    }

    /// <summary>
    /// The places where an army stands, by their indexes in the map's order. The list stays as it is while the armies change.
    /// </summary>
    public List<int> Places
    {
        get
        {
            FileSpots();
            if (_places is null)
            {
                _places = [];
                for (int place = 0; place < map.Places.Count; place++)
                {
                    if (_spots.First(place) != Spots.NoOne)
                    {
                        _places.Add(place);
                    }
                }
            }

            return _places;
        }
    }

    /// <summary>
    /// The places where armies of more than one side stand, neutral being one, by their indexes in the map's order. Nowhere else
    /// can there be a battle. The list stays as it is while the armies change.
    /// </summary>
    public List<int> Contested
    {
        get
        {
            FileSpots();
            ForgetSidesChanged();
            return _contested ??= Places.FindAll(p => SidesAt(p).Count > 1);
        }
    }

    public Army this[int index]
    {
        get => _armies[index];
        set
        {
            var before = _armies[index];
            if (ReferenceEquals(before, value))
            {
                return;
            }

            if (!string.Equals(before.Leader, value.Leader, StringComparison.Ordinal))
            {
                _filed = false;
                LeaderChanges++;
                LeadersTaken += value.Leader is null ? 0 : 1;
            }

            _filed &= string.Equals(before.Id, value.Id, StringComparison.Ordinal);
            _armies[index] = value;
            if (!string.Equals(before.Faction, value.Faction, StringComparison.Ordinal))
            {
                _spotsFiled = false;
                LeaderChanges++;
            }
            else if (_spotsFiled && !Spots.AreSame(before.Position, value.Position))
            {
                ForgetSidesAt(_spots.Of(index));
                _spots.Move(index, value.Position, work);
                ForgetSidesAt(_spots.Of(index));
                _places = _contested = null;
            }
        }
    }

    public void Add(Army army)
    {
        _armies.Add(army);
        LeaderChanges++;
        LeadersTaken += army.Leader is null ? 0 : 1;
        _filed = _spotsFiled = false;
    }

    public void RemoveAt(int index)
    {
        _armies.RemoveAt(index);
        LeaderChanges++;
        _filed = _spotsFiled = false;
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
    public AtSpot<Army> At(string place) => new(_armies, Spots, map.IndexOfPlace(place), work);

    /// <summary>The sides of the armies that stand at <paramref name="place"/> now, each once, in the order of their armies.</summary>
    public IReadOnlyList<Side> SidesAt(string place) => SidesAt(map.IndexOfPlace(place));

    /// <summary>
    /// The sides of the armies that stand at the place with the index <paramref name="place"/> now, each once, in the order of
    /// their armies. It is the same list for as long as no army has come or gone there and no faction has changed side.
    /// </summary>
    public IReadOnlyList<Side> SidesAt(int place)
    {
        FileSpots();
        ForgetSidesChanged();
        return _sidesAt[place] ?? WorkOutSidesAt(place);
    }

    /// <summary>Whether a member of <paramref name="company"/> is the leader of an army, whether they can lead it now or not.</summary>
    public bool HasLeaderFrom(Company company)
    {
        File();
        for (int m = 0; m < company.Members.Count; m++)
        {
            if (_byLeader.First(company.Members[m]) != Chains.End)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>The last of the armies with a leader in <paramref name="company"/> who can lead it, or null if there is none.</summary>
    /// <param name="states">The states and sides of characters, which say who can lead.</param>
    public Army? LastLedFrom(Company company, CharacterStates states)
    {
        File();
        int last = Chains.End;
        for (int m = 0; m < company.Members.Count; m++)
        {
            for (int i = _byLeader.First(company.Members[m]); i > last; i = _byLeader.After(i))
            {
                work.LookedAtOne();
                if (ArmyLeaders.CanLead(_armies[i], states))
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

    private IReadOnlyList<Side> WorkOutSidesAt(int place) =>
        _sidesAt[place] = [.. new AtSpot<Army>(_armies, _spots, place, work).Select(sides.SideOf).Distinct()];

    private void ForgetSidesAt(int spot)
    {
        if (spot < _sidesAt.Length)
        {
            _sidesAt[spot] = null;
        }
    }

    /// <summary>Forgets the sides at every place if a faction has changed side since they were worked out.</summary>
    private void ForgetSidesChanged()
    {
        if (_sidesAsOf != sides.Changes.Count)
        {
            Array.Clear(_sidesAt);
            _contested = null;
            _sidesAsOf = sides.Changes.Count;
        }
    }

    /// <summary>Files the armies under the spots they are at, if one has come or gone since.</summary>
    private void FileSpots()
    {
        if (_spotsFiled)
        {
            return;
        }

        _spots.Clear(_armies.Count);
        for (int i = _armies.Count - 1; i >= 0; i--)
        {
            work.LookedAtOne();
            _spots.AddFirst(i, _armies[i].Position);
        }

        _places = _contested = null;
        Array.Clear(_sidesAt);
        _spotsFiled = true;
    }
}
