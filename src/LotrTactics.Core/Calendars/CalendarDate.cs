namespace LotrTactics.Core.Calendars;

/// <summary>
/// A day on a <see cref="Calendar"/>: the year, the index of the period (month or extra day) in the
/// calendar's year, and the day within that period, counted from 1. Dates of one calendar order by
/// year, then period, then day.
/// </summary>
public readonly record struct CalendarDate(int Year, int Period, int Day) : IComparable<CalendarDate>
{
    public int CompareTo(CalendarDate other)
    {
        int byYear = Year.CompareTo(other.Year);
        if (byYear != 0)
        {
            return byYear;
        }

        int byPeriod = Period.CompareTo(other.Period);
        return byPeriod != 0 ? byPeriod : Day.CompareTo(other.Day);
    }

    public static bool operator <(CalendarDate left, CalendarDate right) => left.CompareTo(right) < 0;

    public static bool operator >(CalendarDate left, CalendarDate right) => left.CompareTo(right) > 0;

    public static bool operator <=(CalendarDate left, CalendarDate right) => left.CompareTo(right) <= 0;

    public static bool operator >=(CalendarDate left, CalendarDate right) => left.CompareTo(right) >= 0;
}
