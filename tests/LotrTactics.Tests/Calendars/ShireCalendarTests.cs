using LotrTactics.Core.Calendars;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Build;

namespace LotrTactics.Tests.Calendars;

/// <summary>
/// The Shire Reckoning as the scenario data defines it: twelve 30-day months, given their modern names as
/// Appendix B does, plus the extra days 2 Yule, 1 Lithe, Mid-year's Day, Overlithe (leap years only), 2 Lithe
/// and 1 Yule. Expected dates are worked out by hand from that calendar.
/// </summary>
public class ShireCalendarTests
{
    private static readonly Calendar Shire = CalendarFile.Load(RepoPaths.At("data", "calendars", "shire-reckoning.json"));

    [Theory]
    [InlineData("23 September 3018", "24 September 3018")]
    [InlineData("30 September 3018", "1 October 3018")]
    public void TheNextDayCrossesMonthsOfThirtyDays(string day, string expectedNext)
    {
        Assert.Equal(expectedNext, Next(day));
    }

    [Theory]
    [InlineData("30 June 3018", "1 Lithe 3018")]
    [InlineData("1 Lithe 3018", "Mid-year's Day 3018")]
    [InlineData("Mid-year's Day 3018", "2 Lithe 3018")]
    [InlineData("2 Lithe 3018", "1 July 3018")]
    public void MidsummerHasThreeExtraDaysBetweenJuneAndJuly(string day, string expectedNext)
    {
        Assert.Equal(expectedNext, Next(day));
    }

    [Theory]
    [InlineData("Mid-year's Day 3020", "Overlithe 3020")]
    [InlineData("Overlithe 3020", "2 Lithe 3020")]
    [InlineData("Mid-year's Day 3100", "2 Lithe 3100")]
    public void OverlitheFallsInEveryFourthYearButNotAtTheEndOfACentury(string day, string expectedNext)
    {
        Assert.Equal(expectedNext, Next(day));
    }

    [Theory]
    [InlineData("30 December 3018", "1 Yule 3018")]
    [InlineData("1 Yule 3018", "2 Yule 3019")]
    [InlineData("2 Yule 3019", "1 January 3019")]
    public void TheYearTurnsBetweenTheTwoYuleDays(string day, string expectedNext)
    {
        Assert.Equal(expectedNext, Next(day));
    }

    [Theory]
    [InlineData(3018, 365)]
    [InlineData(3019, 365)]
    [InlineData(3020, 366)]
    [InlineData(3100, 365)]
    public void AYearHas365DaysOr366InALeapYear(int year, int expectedDays)
    {
        var first = Shire.Parse($"2 Yule {year}");
        var day = first;
        int days = 0;
        do
        {
            day = Shire.NextDay(day);
            days++;
        }
        while (day.Year == year);

        Assert.Equal(expectedDays, days);
        Assert.Equal($"2 Yule {year + 1}", Shire.Format(day));
    }

    [Theory]
    [InlineData("23 September 3018", "23 September 3018", 0)]
    [InlineData("23 September 3018", "2 October 3018", 9)]
    [InlineData("23 September 3018", "1 March 3019", 160)]
    [InlineData("1 June 3018", "1 July 3018", 33)]
    [InlineData("1 June 3020", "1 July 3020", 34)]
    [InlineData("2 Yule 3018", "2 Yule 3021", 1096)]
    public void TheDaysBetweenTwoDatesCountTheExtraDaysAndLeapYearsBetweenThemAndAreNegativeBackwards(string from, string to, int days)
    {
        Assert.Equal(days, Shire.DaysBetween(Shire.Parse(from), Shire.Parse(to)));
        Assert.Equal(-days, Shire.DaysBetween(Shire.Parse(to), Shire.Parse(from)));
    }

    [Theory]
    [InlineData("31 September 3018")]
    [InlineData("0 October 3018")]
    [InlineData("Overlithe 3018")]
    [InlineData("23 Septober 3018")]
    [InlineData("23 September")]
    [InlineData("Mid-year's Day")]
    public void TextThatIsNoShireDateIsRejected(string text)
    {
        var e = Assert.Throws<FormatException>(() => Shire.Parse(text));
        Assert.Contains(text, e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void DatesOrderByYearThenThroughTheYear()
    {
        Assert.True(Shire.Parse("30 October 3018") > Shire.Parse("23 September 3018"));
        Assert.True(Shire.Parse("2 Lithe 3018") > Shire.Parse("Mid-year's Day 3018"));
        Assert.True(Shire.Parse("2 Yule 3019") > Shire.Parse("1 Yule 3018"));
    }

    private static string Next(string day) => Shire.Format(Shire.NextDay(Shire.Parse(day)));
}
