using LotrTactics.Core.Calendars;

namespace LotrTactics.Core.Scenarios;

/// <summary>
/// Loads a calendar file:
/// <c>{ "name": ..., "year": [ { "month": "January", "days": 30 } | { "extraDay": "1 Yule" }, ... ],
/// "leapYears": { "every": 4, "exceptEvery": 100 } }</c>. Any period can add <c>"leapYearsOnly": true</c>.
/// </summary>
public static class CalendarFile
{
    /// <exception cref="ScenarioException">The file is missing or does not describe a valid calendar.</exception>
    public static Calendar Load(string path)
    {
        ArgumentNullException.ThrowIfNull(path);

        var data = DataFile.Read<CalendarData>(path, "calendar");
        try
        {
            var year = data.Year.Select((period, index) => ToPeriod(period, index)).ToList();
            var leapYears = data.LeapYears is { } rule ? new LeapYearRule(rule.Every, rule.ExceptEvery) : null;
            return new Calendar(data.Name, year, leapYears);
        }
        catch (ArgumentException e)
        {
            throw new ScenarioException($"The calendar file '{path}' is not valid: {e.Message}", e);
        }
    }

    private static CalendarPeriod ToPeriod(PeriodData period, int index) =>
        period switch
        {
            { Month: { } month, Days: { } days, ExtraDay: null } => CalendarPeriod.Month(month, days, period.LeapYearsOnly),
            { ExtraDay: { } day, Month: null, Days: null } => CalendarPeriod.ExtraDay(day, period.LeapYearsOnly),
            _ => throw new ArgumentException(
                $"year[{index}] must be either {{ \"month\": name, \"days\": count }} or {{ \"extraDay\": name }}."),
        };

    private sealed record CalendarData(string Name, IReadOnlyList<PeriodData> Year, LeapYearsData? LeapYears = null);

    private sealed record PeriodData(string? Month = null, int? Days = null, string? ExtraDay = null, bool LeapYearsOnly = false);

    private sealed record LeapYearsData(int Every, int? ExceptEvery = null);
}
