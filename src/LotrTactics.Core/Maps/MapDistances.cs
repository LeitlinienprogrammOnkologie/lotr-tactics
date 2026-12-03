namespace LotrTactics.Core.Maps;

/// <summary>How far apart two positions on a map are, in travel days.</summary>
internal static class MapDistances
{
    /// <summary>
    /// The fewest travel days between <paramref name="from"/> and <paramref name="to"/>: along the routes between the
    /// places either stands at or between, or straight along the route if both are on the same one.
    /// </summary>
    /// <returns>The travel days, or null if no way joins them.</returns>
    public static decimal? TravelDaysBetween(this Map map, Position from, Position to, WorkCounter work)
    {
        decimal? best = (from, to) is (OnRoute a, OnRoute b) && string.Equals(a.Route, b.Route, StringComparison.Ordinal)
            ? Math.Abs(a.DaysTravelled - (string.Equals(a.From, b.From, StringComparison.Ordinal) ? b.DaysTravelled : map.Route(b.Route).TravelDays - b.DaysTravelled))
            : null;
        foreach (var (place, toPlace) in Ends(map, from))
        {
            var days = map.TravelDaysTo(place, work);
            foreach (var (other, fromOther) in Ends(map, to))
            {
                if (days.TryGetValue(other, out decimal between) && (best is null || toPlace + between + fromOther < best))
                {
                    best = toPlace + between + fromOther;
                }
            }
        }

        return best;
    }

    /// <summary>The places <paramref name="position"/> stands at or between, each with the travel days to it.</summary>
    private static List<(string Place, decimal Days)> Ends(Map map, Position position) =>
        position switch
        {
            AtPlace at => [(at.Place, 0)],
            OnRoute on => [(on.From, on.DaysTravelled), (on.To, map.Route(on.Route).TravelDays - on.DaysTravelled)],
            _ => throw new NotSupportedException($"A {position.GetType().Name} has no distance yet."),
        };
}
