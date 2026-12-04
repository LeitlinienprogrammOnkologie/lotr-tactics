using LotrTactics.Core.Calendars;
using LotrTactics.Core.Maps;

namespace LotrTactics.Core.Beliefs;

/// <summary>
/// A belief that <paramref name="Faction"/> gained through detection (design §6, §9): on <paramref name="Tick"/>, its
/// company <paramref name="Searcher"/> spotted the company <paramref name="Company"/>, with the characters in
/// <paramref name="Members"/>, at <paramref name="Position"/>. A faction can also gain one through a signal (design §5),
/// and then <paramref name="Searcher"/> is the id of the item whose use sent it, or through an incident that gives the
/// company away (design §4.1), and then <paramref name="Searcher"/> is the company itself.
/// </summary>
public sealed record Sighting(
    string Faction,
    string Searcher,
    string Company,
    IReadOnlyList<string> Members,
    Position Position,
    int Tick,
    CalendarDate Date)
{
    /// <summary>Whether another faction gained <paramref name="other"/> when this one was, as its searcher spotted the company.</summary>
    internal bool IsOfTheSameDetectionAs(Sighting other) =>
        string.Equals(Searcher, other.Searcher, StringComparison.Ordinal) && string.Equals(Company, other.Company, StringComparison.Ordinal);
}
