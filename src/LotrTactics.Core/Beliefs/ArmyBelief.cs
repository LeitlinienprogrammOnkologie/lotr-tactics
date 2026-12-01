using LotrTactics.Core.Calendars;
using LotrTactics.Core.Maps;

namespace LotrTactics.Core.Beliefs;

/// <summary>
/// What a faction believes about an army it has sighted (spec, "Beliefs about armies"; design §6): the army fights for
/// <paramref name="Faction"/>, and on <paramref name="Tick"/> (<paramref name="Date"/>) it stood at
/// <paramref name="Position"/> with <paramref name="Strength"/> troops. The belief keeps that position and strength while
/// the army marches on and fights, so it grows stale, and <see cref="AgeOn"/> says how stale it is.
/// </summary>
/// <param name="Faction">The id of the faction the army fights for, which says which side it is on.</param>
/// <param name="Position">
/// Where the army was seen. On a route, its <see cref="OnRoute.DaysTravelled"/> counts the days the army had marched
/// along it, as the run's armies do.
/// </param>
/// <param name="Strength">The faction's estimate of the army's strength: what it was when it was seen.</param>
public sealed record ArmyBelief(string Faction, Position Position, int Strength, int Tick, CalendarDate Date)
{
    /// <summary>How many days old the belief is on <paramref name="tick"/>: 0 on the tick it was learned.</summary>
    public int AgeOn(int tick) => tick - Tick;

    /// <summary>
    /// Whether the belief is more than <paramref name="staleAfter"/> days old on <paramref name="tick"/>. How old is too
    /// old depends on who is asking, so the threshold comes from scenario data.
    /// </summary>
    public bool IsStaleOn(int tick, int staleAfter) => AgeOn(tick) > staleAfter;

    /// <summary>
    /// The place the belief points to: where the army was seen, or, if it was seen on a route, the place it was marching
    /// for.
    /// </summary>
    public string Place =>
        Position switch
        {
            AtPlace at => at.Place,
            OnRoute on => on.To,
            _ => throw new NotSupportedException($"A belief about an army at a {Position.GetType().Name} points to no place yet."),
        };
}
