using LotrTactics.Core.Armies;
using LotrTactics.Core.Maps;

namespace LotrTactics.Core.Runs;

/// <summary>Where armies stand, as companies would.</summary>
internal static class ArmyLists
{
    /// <summary>
    /// Where <paramref name="army"/> stands as a company would: on a route, how many of the route's travel days it has
    /// covered, rather than how many days it has marched at its march pace. This is where its leader's company stands, and
    /// where it is seen from and seen at.
    /// </summary>
    public static Position PositionInTravelDays(this Army army) =>
        army.Position is OnRoute on ? on with { DaysTravelled = on.DaysTravelled / army.MarchPace } : army.Position;
}
