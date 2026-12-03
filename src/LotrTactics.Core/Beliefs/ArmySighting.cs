using LotrTactics.Core.Calendars;
using LotrTactics.Core.Maps;

namespace LotrTactics.Core.Beliefs;

/// <summary>
/// A belief that <paramref name="Faction"/> gained through detection (spec, "Beliefs about armies"; design §9): on
/// <paramref name="Tick"/>, its company or army <paramref name="Searcher"/> spotted the army <paramref name="Army"/> of
/// <paramref name="ArmyFaction"/>, <paramref name="Strength"/> strong, at <paramref name="Position"/>.
/// </summary>
/// <param name="Position">Where the army stood, as the run's armies give it (<see cref="Armies.Army.Position"/>).</param>
public sealed record ArmySighting(
    string Faction,
    string Searcher,
    string Army,
    string ArmyFaction,
    int Strength,
    Position Position,
    int Tick,
    CalendarDate Date)
{
    /// <summary>Whether another faction gained <paramref name="other"/> when this one was, as its searcher spotted the army.</summary>
    internal bool IsOfTheSameDetectionAs(ArmySighting other) =>
        string.Equals(Searcher, other.Searcher, StringComparison.Ordinal) && string.Equals(Army, other.Army, StringComparison.Ordinal);
}
