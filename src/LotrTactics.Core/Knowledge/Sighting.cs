using LotrTactics.Core.Calendars;
using LotrTactics.Core.Maps;

namespace LotrTactics.Core.Knowledge;

/// <summary>
/// A belief that <paramref name="Faction"/> gained through detection (design §6, §9): on <paramref name="Tick"/>, its
/// company <paramref name="Searcher"/> spotted the company <paramref name="Company"/>, with the characters in
/// <paramref name="Members"/>, at <paramref name="Position"/>. A faction can also gain one through a signal (design §5),
/// and then <paramref name="Searcher"/> is the id of the item whose use sent it.
/// </summary>
public sealed record Sighting(
    string Faction,
    string Searcher,
    string Company,
    IReadOnlyList<string> Members,
    Position Position,
    int Tick,
    CalendarDate Date);
