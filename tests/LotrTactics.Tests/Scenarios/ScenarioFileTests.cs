using LotrTactics.Core.Scenarios;

namespace LotrTactics.Tests.Scenarios;

/// <summary>Scenario data that is wrong fails to load, with a message that says where and why.</summary>
public class ScenarioFileTests
{
    [Theory]
    [InlineData("\"start\": \"23 September 3018\"", "\"start\": \"31 September 3018\"", "start", "September has 30 days")]
    [InlineData("\"{date}: the run starts.\"", "\"{date}: the hobbits reach {place}.\"", "templates.start", "{place}")]
    [InlineData("\"{date}: the run starts.\"", "\"{date: the run starts.\"", "templates.start", "never closed")]
    [InlineData("\"date\": \"30 October 3018\"", "\"date\": \"Overlithe 3018\"", "endConditions[0].date", "leap years")]
    [InlineData("\"{date}: the deadline passes.\"", "\"{day}: the deadline passes.\"", "endConditions[0].template", "{day}")]
    [InlineData("\"kind\": \"date\"", "\"kind\": \"sunset\"", "sunset", "")]
    [InlineData("\"kind\": \"date\", ", "", "endConditions[0]", "")]
    [InlineData("\"id\": \"deadline\"", "\"id\": \"\"", "endConditions[0].id", "")]
    [InlineData("\"templates\"", "\"templats\"", "templats", "")]
    public void InvalidScenarioDataIsRejectedWithItsLocation(string valid, string invalid, string expectedLocation, string expectedReason)
    {
        string json = TestScenario.Json(start: "23 September 3018", end: "30 October 3018");
        Assert.Contains(valid, json, StringComparison.Ordinal);

        var e = Assert.Throws<ScenarioException>(() => TestScenario.Load(json.Replace(valid, invalid, StringComparison.Ordinal)));

        Assert.Contains("scenario.json", e.Message, StringComparison.Ordinal);
        Assert.Contains(expectedLocation, e.Message, StringComparison.Ordinal);
        Assert.Contains(expectedReason, e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AScenarioWithoutEndConditionsIsRejected()
    {
        string json = TestScenario.Json(start: "23 September 3018", end: "30 October 3018");
        int start = json.IndexOf('[', StringComparison.Ordinal);
        int end = json.LastIndexOf(']');

        var e = Assert.Throws<ScenarioException>(() => TestScenario.Load(json[..(start + 1)] + json[end..]));

        Assert.Contains("endConditions", e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AMissingCalendarFileIsNamed()
    {
        string json = TestScenario.Json(start: "23 September 3018", end: "30 October 3018")
            .Replace(TestScenario.ShireCalendar, "no-such-calendar.json", StringComparison.Ordinal);

        var e = Assert.Throws<ScenarioException>(() => TestScenario.Load(json));

        Assert.Contains("no-such-calendar.json", e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AMissingScenarioFileIsNamed()
    {
        var e = Assert.Throws<ScenarioException>(() => ScenarioFile.Load("no-such-scenario.json"));

        Assert.Contains("no-such-scenario.json", e.Message, StringComparison.Ordinal);
    }
}
