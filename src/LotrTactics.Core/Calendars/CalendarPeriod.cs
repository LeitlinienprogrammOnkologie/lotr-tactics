namespace LotrTactics.Core.Calendars;

/// <summary>
/// One part of a calendar's year, in order: a month of several days, or an extra day that belongs to
/// no month. A period marked <see cref="LeapYearsOnly"/> occurs only in leap years.
/// </summary>
public sealed record CalendarPeriod(string Name, int Days, bool IsMonth, bool LeapYearsOnly)
{
    public static CalendarPeriod Month(string name, int days, bool leapYearsOnly = false) => new(name, days, true, leapYearsOnly);

    public static CalendarPeriod ExtraDay(string name, bool leapYearsOnly = false) => new(name, 1, false, leapYearsOnly);
}

/// <summary>A year is a leap year when it divides by <see cref="Every"/>, unless it divides by <see cref="ExceptEvery"/>.</summary>
public sealed record LeapYearRule(int Every, int? ExceptEvery);
