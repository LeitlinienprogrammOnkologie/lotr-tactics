using System.Globalization;

namespace LotrTactics.Core.Calendars;

/// <summary>
/// A calendar defined entirely by scenario data: the periods of its year in order, and which years are
/// leap years. A run advances one day per tick on it. Dates read and print as "23 September 3018" for a
/// day in a month, and as "Mid-year's Day 3018" for an extra day.
/// </summary>
public sealed class Calendar
{
    public Calendar(string name, IReadOnlyList<CalendarPeriod> year, LeapYearRule? leapYears)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(year);

        if (year.Count == 0)
        {
            throw new ArgumentException("A calendar's year needs at least one month or extra day.", nameof(year));
        }

        if (year.FirstOrDefault(p => string.IsNullOrWhiteSpace(p.Name) || p.Days < 1) is { } empty)
        {
            throw new ArgumentException($"Every month and extra day needs a name and at least one day, but '{empty.Name}' has {empty.Days}.", nameof(year));
        }

        if (year.GroupBy(p => p.Name, StringComparer.Ordinal).FirstOrDefault(g => g.Count() > 1) is { } twice)
        {
            throw new ArgumentException($"Every month and extra day needs its own name, but '{twice.Key}' appears {twice.Count()} times.", nameof(year));
        }

        if (year.All(p => p.LeapYearsOnly))
        {
            throw new ArgumentException("A calendar's year needs at least one month or extra day outside leap years.", nameof(year));
        }

        if (leapYears is { Every: < 1 } or { ExceptEvery: < 1 })
        {
            throw new ArgumentException(
                $"leapYears needs every and exceptEvery to be at least 1, but they are {leapYears.Every} and {leapYears.ExceptEvery}.",
                nameof(leapYears));
        }

        Name = name;
        Year = year;
        LeapYears = leapYears;
    }

    public string Name { get; }

    public IReadOnlyList<CalendarPeriod> Year { get; }

    public LeapYearRule? LeapYears { get; }

    public bool IsLeapYear(int year) =>
        LeapYears is { } rule && year % rule.Every == 0 && !(rule.ExceptEvery is { } except && year % except == 0);

    public CalendarDate NextDay(CalendarDate date)
    {
        if (date.Day < Year[date.Period].Days)
        {
            return date with { Day = date.Day + 1 };
        }

        int year = date.Year;
        int period = date.Period;
        do
        {
            period++;
            if (period == Year.Count)
            {
                period = 0;
                year++;
            }
        }
        while (!Occurs(Year[period], year));

        return new CalendarDate(year, period, 1);
    }

    /// <summary>How many days <paramref name="to"/> comes after <paramref name="from"/>, or less than 0 if it comes before.</summary>
    public int DaysBetween(CalendarDate from, CalendarDate to)
    {
        if (to < from)
        {
            return -DaysBetween(to, from);
        }

        int days = DaysBefore(to) - DaysBefore(from);
        for (int year = from.Year; year < to.Year; year++)
        {
            days += Year.Where(p => Occurs(p, year)).Sum(p => p.Days);
        }

        return days;
    }

    public string Format(CalendarDate date)
    {
        var period = Year[date.Period];
        return period.IsMonth
            ? string.Create(CultureInfo.InvariantCulture, $"{date.Day} {period.Name} {date.Year}")
            : string.Create(CultureInfo.InvariantCulture, $"{period.Name} {date.Year}");
    }

    /// <summary>Reads a date written as <see cref="Format"/> writes it.</summary>
    /// <exception cref="FormatException">The text is not a date on this calendar.</exception>
    public CalendarDate Parse(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        int yearStart = text.LastIndexOf(' ');
        if (yearStart <= 0 || !int.TryParse(text.AsSpan(yearStart + 1), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int year))
        {
            throw NotADate(text, "it should end with a year");
        }

        string head = text[..yearStart];
        for (int i = 0; i < Year.Count; i++)
        {
            if (!Year[i].IsMonth && string.Equals(Year[i].Name, head, StringComparison.Ordinal))
            {
                return Checked(text, new CalendarDate(year, i, 1));
            }
        }

        int monthStart = head.IndexOf(' ', StringComparison.Ordinal);
        if (monthStart <= 0 || !int.TryParse(head.AsSpan(0, monthStart), NumberStyles.None, CultureInfo.InvariantCulture, out int day))
        {
            throw NotADate(text, "it should be a day and a month, or an extra day, followed by a year");
        }

        string month = head[(monthStart + 1)..];
        for (int i = 0; i < Year.Count; i++)
        {
            if (Year[i].IsMonth && string.Equals(Year[i].Name, month, StringComparison.Ordinal))
            {
                return Checked(text, new CalendarDate(year, i, day));
            }
        }

        throw NotADate(text, $"it has no month or extra day called '{month}'");
    }

    private CalendarDate Checked(string text, CalendarDate date)
    {
        var period = Year[date.Period];
        if (date.Day < 1 || date.Day > period.Days)
        {
            throw NotADate(text, string.Create(CultureInfo.InvariantCulture, $"{period.Name} has {period.Days} days"));
        }

        if (!Occurs(period, date.Year))
        {
            throw NotADate(text, string.Create(CultureInfo.InvariantCulture, $"{period.Name} occurs only in leap years, and {date.Year} is not one"));
        }

        return date;
    }

    /// <summary>The days of <paramref name="date"/>'s year that come before it.</summary>
    private int DaysBefore(CalendarDate date) =>
        Year.Take(date.Period).Where(p => Occurs(p, date.Year)).Sum(p => p.Days) + date.Day - 1;

    private bool Occurs(CalendarPeriod period, int year) => !period.LeapYearsOnly || IsLeapYear(year);

    private FormatException NotADate(string text, string reason) => new($"'{text}' is not a date in the {Name}: {reason}.");
}
