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
    /// The anchors yet to roll that need a member of <paramref name="company"/> at the place it stands at, whatever else they
    /// wait for. On a route it stands nowhere, and none do.
    /// </summary>
    public IReadOnlyList<Anchor> NeedingOneOf(Company company)
    {
        if (company.Position is not AtPlace at || !_byPlace.TryGetValue(at.Place, out var there))
        {
            return [];
        }

        List<Entry>? due = null;
        for (int i = 0; i < company.Members.Count; i++)
        {
            if (there.TryGetValue(company.Members[i], out var needing))
            {
                (due ??= []).AddRange(needing);
            }
        }

        return due is null ? [] : [.. due.Where(e => !_hasRolled(e.Anchor.Id)).DistinctBy(e => e.Order).OrderBy(e => e.Order).Select(e => e.Anchor)];
    }

    /// <summary>
    /// The anchors yet to roll whose dates <paramref name="date"/> is not outside. Dates only move on, so an anchor whose last
    /// date is past can never roll, and is not looked at again.
    /// </summary>
    public IEnumerable<Anchor> OpenOn(CalendarDate date)
    {
        while (_toOpen is [.., var next] && next.From <= date)
        {
            _toOpen.RemoveAt(_toOpen.Count - 1);
            int after = _open.FindIndex(e => e.Order > next.Order);
            _open.Insert(after < 0 ? _open.Count : after, next);
        }

        _open.RemoveAll(e => e.To < date || _hasRolled(e.Anchor.Id));
        foreach (var entry in _open)
        {
            yield return entry.Anchor;
        }
    }

    /// <param name="Order">Where the scenario lists the anchor.</param>
    /// <param name="From">The first date it can roll on, or null if it has none.</param>
    /// <param name="To">The last date it can roll on, or null if it has none.</param>
    private readonly record struct Entry(Anchor Anchor, int Order, CalendarDate? From, CalendarDate? To);
}
