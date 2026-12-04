using LotrTactics.Core.Decisions;
using LotrTactics.Core.Maps;

namespace LotrTactics.Core.Armies;

/// <summary>
/// A body of nameless troops (design §5): its <paramref name="Strength"/>, the whole number of troops in it, and its
/// <paramref name="Morale"/>, from <see cref="LowestMorale"/> to <see cref="HighestMorale"/>, for
/// <paramref name="Faction"/>, at <paramref name="Position"/>, striving for <paramref name="Goals"/> (design §7). Armies
/// never count towards the ending (ADR-0003). Plain data, so a run's armies can be written out (ADR-0004).
/// </summary>
/// <param name="Faction">The id of the faction the army fights for, whose side is the army's side.</param>
public sealed record Army(
    string Id, string Name, string Faction, int Strength, double Morale, Position Position, IReadOnlyList<Goal> Goals)
{
    public const double LowestMorale = 0;

    public const double HighestMorale = 100;

    /// <summary>
    /// How many days the army takes to march each travel day of a route: below 1 for riders, above 1 for slow troops. A
    /// route of 2 travel days takes an army with a march pace of 0.5 one day. On a route, the army's
    /// <see cref="OnRoute.DaysTravelled"/> counts the days it has marched along it.
    /// </summary>
    public decimal MarchPace { get; init; } = 1;

    /// <summary>
    /// The id of the character who leads the army, its army leader (not to be taken for a faction's leader), or null if
    /// it has none. While they lead it, their company marches with the army and makes no way of its own. Once they are
    /// killed, subdued, give up or switch side, the army goes on without a leader (design §9).
    /// </summary>
    public string? Leader { get; init; }

    /// <summary>
    /// The army with its strength and morale moved outside a battle, as by an anchor: its strength never below 0, and its
    /// morale from <see cref="LowestMorale"/> to <see cref="HighestMorale"/>. Morale this takes below the break threshold
    /// breaks the army only after the next round it fights, since armies break in battle alone (design §9).
    /// </summary>
    public Army Adjust(int strengthBy, double moraleBy) =>
        this with
        {
            Strength = Math.Max(0, Strength + strengthBy),
            Morale = Math.Clamp(Morale + moraleBy, LowestMorale, HighestMorale),
        };
}
