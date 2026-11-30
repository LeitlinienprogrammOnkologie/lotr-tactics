using LotrTactics.Core.Calendars;
using LotrTactics.Core.Maps;

namespace LotrTactics.Core.Knowledge;

/// <summary>
/// Where a faction believes a character or company is (design §6): the last position it learned of, and the tick and
/// date it learned it on. A belief keeps its position while the truth moves on, so it grows stale, and
/// <see cref="AgeOn"/> says how stale it is.
/// </summary>
public sealed record PositionBelief(Position Position, int Tick, CalendarDate Date)
{
    /// <summary>How many days old the belief is on <paramref name="tick"/>: 0 on the tick it was learned.</summary>
    public int AgeOn(int tick) => tick - Tick;

    /// <summary>
    /// Whether the belief is more than <paramref name="staleAfter"/> days old on <paramref name="tick"/>. How old is too
    /// old depends on who is asking, so the threshold comes from scenario data, such as a hunt goal's.
    /// </summary>
    public bool IsStaleOn(int tick, int staleAfter) => AgeOn(tick) > staleAfter;

    /// <summary>
    /// The place the belief points to: where the company or character was seen, or, if they were seen on a route, the
    /// place they were making for.
    /// </summary>
    public string Place =>
        Position switch
        {
            AtPlace at => at.Place,
            OnRoute on => on.To,
            _ => throw new NotSupportedException($"A belief about a {Position.GetType().Name} points to no place yet."),
        };
}
