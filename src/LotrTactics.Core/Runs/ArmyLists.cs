using LotrTactics.Core.Armies;
using LotrTactics.Core.Maps;

namespace LotrTactics.Core.Runs;

/// <summary>Finding armies in a run's armies, and where they stand.</summary>
internal static class ArmyLists
{
    /// <summary>The armies in <paramref name="armies"/> that stand at <paramref name="place"/>, in their order.</summary>
    public static IEnumerable<Army> At(this IEnumerable<Army> armies, string place) =>
        armies.Where(a => a.Position is AtPlace at && string.Equals(at.Place, place, StringComparison.Ordinal));

    /// <summary>The army with the id <paramref name="id"/>, which must be among <paramref name="armies"/>.</summary>
    public static Army WithId(this IEnumerable<Army> armies, string id) =>
        armies.First(a => string.Equals(a.Id, id, StringComparison.Ordinal));

    /// <summary>
    /// Where <paramref name="army"/> stands as a company would: on a route, how many of the route's travel days it has
    /// covered, rather than how many days it has marched at its march pace. This is where its leader's company stands, and
    /// where it is seen from and seen at.
    /// </summary>
    public static Position PositionInTravelDays(this Army army) =>
        army.Position is OnRoute on ? on with { DaysTravelled = on.DaysTravelled / army.MarchPace } : army.Position;
}
