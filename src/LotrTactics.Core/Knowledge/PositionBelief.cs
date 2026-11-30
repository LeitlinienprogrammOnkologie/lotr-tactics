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
}
