using LotrTactics.Core.Calendars;
using LotrTactics.Core.Scenarios;

namespace LotrTactics.MapImport;

/// <summary>
/// Gives traced routes their travel days. ME-GIS isn't drawn to Tolkien's scale, so travel days come from journeys
/// the books date, and lengths in the layers only split each journey between its routes (design §5).
/// </summary>
internal static class Calibration
{
    /// <summary>
    /// The travel days of each of <paramref name="routes"/>, in the same order, and the pace of each terrain in km a
    /// day. Routes on a dated journey get their share of its days. Every other route goes at its terrain's pace: the
    /// kilometres the dated journeys cover on that terrain divided by the days they take for them, or the recipe's
    /// kmPerDay for a terrain no journey crosses.
    /// </summary>
    /// <param name="resolve">Turns a path in the recipe into a full path.</param>
    public static (IReadOnlyList<decimal> Days, IReadOnlyDictionary<string, double> KmPerDay) TravelDays(
        Recipe recipe, IReadOnlyList<TracedRoute> routes, Func<string, string> resolve)
    {
        var days = new decimal?[routes.Count];
        var covered = new Dictionary<string, (double Metres, double Days)>(StringComparer.Ordinal);
        if (recipe.Calibration is { } calibration)
        {
            Calibrate(calibration, routes, resolve, days, covered);
        }

        var kmPerDay = new Dictionary<string, double>(recipe.KmPerDay ?? new Dictionary<string, double>(), StringComparer.Ordinal);
        foreach (var (terrain, (metres, spent)) in covered)
        {
            if (!kmPerDay.TryAdd(terrain, metres / 1000 / spent))
            {
                throw new MapImportException($"kmPerDay gives the terrain '{terrain}' a pace, but the calibrated journeys already set it.");
            }
        }

        return (routes.Select((route, i) => days[i] ?? Paced(route, i, kmPerDay)).ToList(), kmPerDay);
    }

    /// <summary>
    /// Calibrates each journey in turn. Travellers set out at the start of the first stop's date and arrive at every
    /// later dated stop by the end of its date. A route an earlier journey calibrated keeps its days; the rest of each
    /// leg's days between two dated stops are split over its other routes in proportion to their lengths, to a tenth of
    /// a day, rounding the running total so that the leg's days add up exactly. Adds the metres and the exact days of
    /// every route it calibrates to <paramref name="covered"/>, by terrain.
    /// </summary>
    private static void Calibrate(
        RecipeCalibration calibration,
        IReadOnlyList<TracedRoute> routes,
        Func<string, string> resolve,
        decimal?[] days,
        Dictionary<string, (double Metres, double Days)> covered)
    {
        Calendar calendar;
        try
        {
            calendar = CalendarFile.Load(resolve(calibration.Calendar));
        }
        catch (ScenarioException e)
        {
            throw new MapImportException($"The calibration's calendar cannot be read: {e.Message}", e);
        }

        if (calibration.Journeys.Count == 0)
        {
            throw new MapImportException("The calibration needs at least one dated journey.");
        }

        for (int j = 0; j < calibration.Journeys.Count; j++)
        {
            CalibrateJourney($"journeys[{j}]", calibration.Journeys[j].Stops, calendar, routes, days, covered);
        }
    }

    private static void CalibrateJourney(
        string journey,
        IReadOnlyList<RecipeStop> stops,
        Calendar calendar,
        IReadOnlyList<TracedRoute> routes,
        decimal?[] days,
        Dictionary<string, (double Metres, double Days)> covered)
    {
        if (stops.Count == 0 || stops[0].Date is null || stops.Skip(1).All(s => s.Date is null))
        {
            throw new MapImportException($"The calibrated journey {journey} needs a date on its first stop and on at least one more.");
        }

        var path = Enumerable.Range(0, stops.Count - 1).Select(s => RouteBetween(journey, routes, stops[s].Place, stops[s + 1].Place)).ToList();
        if (path.GroupBy(r => r).FirstOrDefault(g => g.Count() > 1) is { } twice)
        {
            throw new MapImportException($"The calibrated journey {journey} takes the route '{routes[twice.Key].Route.Id}' more than once.");
        }

        var setOut = DateOf(journey, stops[0], calendar);
        int legStart = 0;
        decimal arrivedBy = 0;
        for (int i = 1; i < stops.Count; i++)
        {
            if (stops[i].Date is null)
            {
                continue;
            }

            var date = DateOf(journey, stops[i], calendar);
            decimal by = date < setOut ? 0 : DaysFrom(calendar, setOut, date) + 1;
            if (by <= arrivedBy)
            {
                throw new MapImportException(
                    $"The calibrated journey {journey} reaches '{stops[i].Place}' on {stops[i].Date}, but a dated stop must come later than the one before it, and no earlier than the day the journey sets out.");
            }

            var leg = path.GetRange(legStart, i - legStart);
            var free = leg.Where(r => days[r] is null).ToList();
            decimal kept = leg.Sum(r => days[r] ?? 0);
            decimal spare = by - arrivedBy - kept;
            if (spare < 0 || (spare == 0 && free.Count > 0))
            {
                throw new MapImportException(
                    $"The calibrated journey {journey} reaches '{stops[i].Place}' on {stops[i].Date}, {by - arrivedBy} days after the stop before, but routes earlier journeys calibrated already take {kept} days of that" +
                    (free.Count > 0 ? $", leaving none for '{routes[free[0]].Route.Id}'." : "."));
            }

            double length = free.Sum(r => routes[r].Length);
            double along = 0;
            decimal done = 0;
            foreach (int r in free)
            {
                along += routes[r].Length;
                decimal upTo = Math.Round((decimal)(along / length) * spare, 1, MidpointRounding.AwayFromZero);
                days[r] = upTo - done;
                done = upTo;

                string terrain = routes[r].Route.Terrain;
                var (metres, spent) = covered.GetValueOrDefault(terrain);
                covered[terrain] = (metres + routes[r].Length, spent + ((double)spare * routes[r].Length / length));
            }

            legStart = i;
            arrivedBy = by;
        }
    }

    private static int RouteBetween(string journey, IReadOnlyList<TracedRoute> routes, string from, string to)
    {
        for (int i = 0; i < routes.Count; i++)
        {
            var route = routes[i].Route;
            if (route.Joins(from) && route.Joins(to))
            {
                return i;
            }
        }

        throw new MapImportException($"The calibrated journey {journey} goes from '{from}' to '{to}', but no route joins them.");
    }

    private static CalendarDate DateOf(string journey, RecipeStop stop, Calendar calendar)
    {
        try
        {
            return calendar.Parse(stop.Date!);
        }
        catch (FormatException e)
        {
            throw new MapImportException($"The calibrated journey {journey} has a stop '{stop.Place}' with a date the calendar cannot read: {e.Message}", e);
        }
    }

    /// <summary>How many days on from <paramref name="from"/> <paramref name="to"/> is.</summary>
    private static int DaysFrom(Calendar calendar, CalendarDate from, CalendarDate to)
    {
        int days = 0;
        for (var date = from; date < to; date = calendar.NextDay(date))
        {
            days++;
        }

        return days;
    }

    private static decimal Paced(TracedRoute route, int index, IReadOnlyDictionary<string, double> kmPerDay)
    {
        string terrain = route.Route.Terrain;
        if (!kmPerDay.TryGetValue(terrain, out double pace) || !(pace > 0))
        {
            throw new MapImportException(
                $"routes[{index}] has the terrain '{terrain}', which needs a kmPerDay of more than 0, as no calibrated journey sets its pace.");
        }

        return Math.Max(0.1m, Math.Round((decimal)(route.Length / (pace * 1000)), 1, MidpointRounding.AwayFromZero));
    }
}
