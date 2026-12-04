using LotrTactics.Core.Anchors;
using LotrTactics.Core.Calendars;
using LotrTactics.Core.Characters;
using LotrTactics.Core.Maps;

namespace LotrTactics.Core.Runs;

/// <summary>
/// The anchors of a run that have yet to roll, filed by what they wait for, so that a day looks only at those that could
/// roll on it: by the places they need someone at and whom they need there (<see cref="CharactersAtPlace"/>), and by the dates
/// they can roll between (<see cref="DateWindow"/>). Wherever they are filed, they keep the scenario's order.
/// </summary>
internal sealed class PendingAnchors
{
    private readonly Func<string, bool> _hasRolled;

    /// <summary>By place, those that need each character there.</summary>
    private readonly Dictionary<string, Dictionary<string, List<Entry>>> _byPlace = new(StringComparer.Ordinal);
    private readonly List<Entry> _open = [];

    /// <summary>Those whose first date is still to come, the soonest last.</summary>
    private readonly List<Entry> _toOpen = [];

    /// <summary>What <see cref="NeedingOneOf"/> last found.</summary>
    private readonly List<Entry> _due = [];

    /// <param name="hasRolled">Whether the anchor with this id has rolled, as the run goes on.</param>
    public PendingAnchors(IReadOnlyList<Anchor> anchors, Func<string, bool> hasRolled)
    {
        _hasRolled = hasRolled;
        for (int i = 0; i < anchors.Count; i++)
        {
            var anchor = anchors[i];
            var windows = anchor.Preconditions.OfType<DateWindow>().ToList();
            var entry = new Entry(anchor, i, windows.Max(w => w.From), windows.Min(w => w.To));
            (entry.From is null ? _open : _toOpen).Add(entry);
            foreach (var wanted in anchor.Preconditions.OfType<CharactersAtPlace>())
            {
                if (!_byPlace.TryGetValue(wanted.Place, out var there))
                {
                    _byPlace.Add(wanted.Place, there = new(StringComparer.Ordinal));
                }

                foreach (string character in wanted.Characters)
                {
                    if (!there.TryGetValue(character, out var needing))
                    {
                        there.Add(character, needing = []);
                    }

                    needing.Add(entry);
                }
            }
        }

        _toOpen.Sort((a, b) => b.From!.Value.CompareTo(a.From!.Value));
    }

    /// <summary>
    /// The anchors yet to roll whose dates <paramref name="date"/> is not outside, and that need a member of
    /// <paramref name="company"/> at the place it stands at. On a route it stands nowhere, and none do. The list is good until
    /// the next call.
    /// </summary>
    public List<Entry> NeedingOneOf(Company company, CalendarDate date)
    {
        _due.Clear();
        if (company.Position is AtPlace at && _byPlace.TryGetValue(at.Place, out var there))
        {
            for (int i = 0; i < company.Members.Count; i++)
            {
                if (there.TryGetValue(company.Members[i], out var needing))
                {
                    AddDue(needing, date);
                }
            }
        }

        return _due;
    }

    /// <summary>Whether any anchor yet to roll, on whatever dates, needs a member of <paramref name="company"/> at the place it stands at.</summary>
    public bool MayNeedOneOf(Company company)
    {
        if (company.Position is AtPlace at && _byPlace.TryGetValue(at.Place, out var there))
        {
            for (int i = 0; i < company.Members.Count; i++)
            {
                if (there.TryGetValue(company.Members[i], out var needing) && !needing.TrueForAll(e => _hasRolled(e.Anchor.Id)))
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>
    /// The anchors yet to roll whose dates <paramref name="date"/> is not outside. Dates only move on, so an anchor whose last
    /// date is past can never roll, and is not looked at again. The list is good until the next call.
    /// </summary>
    public List<Entry> OpenOn(CalendarDate date)
    {
        while (_toOpen is [.., var next] && next.From <= date)
        {
            _toOpen.RemoveAt(_toOpen.Count - 1);
            Insert(_open, next);
        }

        _open.RemoveAll(e => e.To < date || _hasRolled(e.Anchor.Id));
        return _open;
    }

    /// <summary>Adds those of <paramref name="needing"/> yet to roll that aren't due already, in the scenario's order.</summary>
    private void AddDue(List<Entry> needing, CalendarDate date)
    {
        foreach (var entry in needing)
        {
            if (!(entry.From > date) && !(entry.To < date) && !_hasRolled(entry.Anchor.Id) && !_due.Contains(entry))
            {
                Insert(_due, entry);
            }
        }
    }

    private static void Insert(List<Entry> entries, Entry entry)
    {
        int after = entries.Count;
        while (after > 0 && entries[after - 1].Order > entry.Order)
        {
            after--;
        }

        entries.Insert(after, entry);
    }

    /// <summary>An anchor of a run that has yet to roll.</summary>
    /// <param name="Order">Where the scenario lists the anchor.</param>
    /// <param name="From">The first date it can roll on, or null if it has none.</param>
    /// <param name="To">The last date it can roll on, or null if it has none.</param>
    internal sealed record Entry(Anchor Anchor, int Order, CalendarDate? From, CalendarDate? To)
    {
        public bool Equals(Entry? other) => ReferenceEquals(this, other);

        public override int GetHashCode() => Order;
    }
}
