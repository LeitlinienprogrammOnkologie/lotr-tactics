namespace LotrTactics.Core.Maps;

/// <summary>How far apart two positions on a map are, in travel days.</summary>
internal static class MapDistances
{
    /// <summary>The most places a position stands at or between.</summary>
    public const int MostEnds = 2;

    /// <summary>
    /// The fewest travel days between <paramref name="from"/> and <paramref name="to"/>: along the routes between the
    /// places either stands at or between, or straight along the route if both are on the same one.
    /// </summary>
    /// <returns>The travel days, or null if no way joins them.</returns>
    public static decimal? TravelDaysBetween(this Map map, Position from, Position to)
    {
        decimal? best = (from, to) is (OnRoute a, OnRoute b) && string.Equals(a.Route, b.Route, StringComparison.Ordinal)
            ? Math.Abs(a.DaysTravelled - (string.Equals(a.From, b.From, StringComparison.Ordinal) ? b.DaysTravelled : map.Route(b.Route).TravelDays - b.DaysTravelled))
            : null;
        Span<(int Place, decimal Days)> places = stackalloc (int, decimal)[MostEnds];
        Span<(int Place, decimal Days)> others = stackalloc (int, decimal)[MostEnds];
        places = places[..map.EndsOf(from, places)];
        others = others[..map.EndsOf(to, others)];
        foreach (var (place, toPlace) in places)
        {
            var daysToPlace = map.DaysTo(place);
            foreach (var (other, fromOther) in others)
            {
                if (daysToPlace.From(other) is { } between && (best is null || toPlace + between + fromOther < best))
                {
                    best = toPlace + between + fromOther;
                }
            }
        }

        return best;
    }

    /// <summary>
    /// Finds the places <paramref name="position"/> stands at or between, each with the travel days to it, and puts them in
    /// <paramref name="ends"/>, which has room for <see cref="MostEnds"/>.
    /// </summary>
    /// <returns>How many there are.</returns>
    public static int EndsOf(this Map map, Position position, Span<(int Place, decimal Days)> ends)
    {
        switch (position)
        {
            case AtPlace at:
                ends[0] = (map.IndexOfPlace(at.Place), 0);
                return 1;
            case OnRoute on:
                ends[0] = (map.IndexOfPlace(on.From), on.DaysTravelled);
                ends[1] = (map.IndexOfPlace(on.To), map.Route(on.Route).TravelDays - on.DaysTravelled);
                return 2;
            default:
                throw new NotSupportedException($"A {position.GetType().Name} has no distance yet.");
        }
    }
}
