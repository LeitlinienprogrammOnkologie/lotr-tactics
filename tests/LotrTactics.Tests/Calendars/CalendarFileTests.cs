using LotrTactics.Core.Scenarios;

namespace LotrTactics.Tests.Calendars;

/// <summary>Calendar data that a run could not tick through fails to load, with the reason.</summary>
public class CalendarFileTests
{
    [Theory]
    [InlineData("""{ "name": "Empty", "year": [] }""", "at least one")]
    [InlineData("""{ "name": "Short", "year": [ { "month": "Nought", "days": 0 } ] }""", "Nought")]
    [InlineData("""{ "name": "Twice", "year": [ { "month": "Same", "days": 30 }, { "extraDay": "Same" } ] }""", "Same")]
    [InlineData("""{ "name": "Rare", "year": [ { "extraDay": "Leap Day", "leapYearsOnly": true } ], "leapYears": { "every": 4 } }""", "leap years")]
    [InlineData("""{ "name": "Never", "year": [ { "month": "Only", "days": 30 } ], "leapYears": { "every": 0 } }""", "every")]
    [InlineData("""{ "name": "Never", "year": [ { "month": "Only", "days": 30 } ], "leapYears": { "every": 4, "exceptEvery": 0 } }""", "exceptEvery")]
    [InlineData("""{ "name": "Mixed", "year": [ { "month": "Only", "days": 30, "extraDay": "Odd" } ] }""", "year[0]")]
    public void ACalendarARunCouldNotTickThroughIsRejected(string json, string expectedReason)
    {
        var directory = Directory.CreateTempSubdirectory("lotr-tactics-test-");
        try
        {
            string path = Path.Combine(directory.FullName, "calendar.json");
            File.WriteAllText(path, json);

            var e = Assert.Throws<ScenarioException>(() => CalendarFile.Load(path));

            Assert.Contains("calendar.json", e.Message, StringComparison.Ordinal);
            Assert.Contains(expectedReason, e.Message, StringComparison.Ordinal);
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }
}
