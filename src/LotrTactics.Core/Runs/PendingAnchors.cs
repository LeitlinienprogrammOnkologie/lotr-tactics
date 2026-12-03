using LotrTactics.Core.Anchors;
using LotrTactics.Core.Calendars;

namespace LotrTactics.Core.Runs;

/// <summary>
/// The anchors of a run that have yet to roll, filed by what they wait for, so that a day looks only at those that could
/// roll on it: by the places they need someone at (<see cref="CharactersAtPlace"/>), and by the dates they can roll between
/// (<see cref="DateWindow"/>). Wherever they are filed, they keep the scenario's order.
/// </summary>
internal sealed class PendingAnchors
{
    private readonly Func<string, bool> _hasRolled;
    private readonly Dictionary<string, List<Anchor>> _byPlace = new(StringComparer.Ordinal);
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
            foreach (string place in anchor.Preconditions.OfType<CharactersAtPlace>().Select(at => at.Place).Distinct(StringComparer.Ordinal))
            {
                if (!_byPlace.TryGetValue(place, out var there))
                {
                    _byPlace.Add(place, there = []);
                }

                there.Add(anchor);
            }
        }

        _toOpen.Sort((a, b) => b.From!.Value.CompareTo(a.From!.Value));
    }

    /// <summary>
    /// The anchors yet to roll that need someone at <paramref name="place"/>, whatever else they wait for. One that rolls while
    /// they are gone through is not come to again.
    /// </summary>
    public IEnumerable<Anchor> NeedingSomeoneAt(string place)
    {
        if (!_byPlace.TryGetValue(place, out var there))
        {
            yield break;
        }

        foreach (var anchor in there)
        {
            if (!_hasRolled(anchor.Id))
            {
                yield return anchor;
            }
        }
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
