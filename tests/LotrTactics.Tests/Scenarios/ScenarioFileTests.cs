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

    [Theory]
    [InlineData("\"place\": \"coldwell\"", "\"place\": \"eastmoor\"", "characters[0].goals[0].place", "eastmoor")]
    [InlineData("\"weight\": 1 }", "\"weight\": 0 }", "characters[0].goals[0].weight", "more than 0")]
    [InlineData("\"kind\": \"reachPlace\"", "\"kind\": \"conquer\"", "conquer", "")]
    [InlineData("{ \"id\": \"friend\"", "{ \"id\": \"walker\"", "characters[1].id", "walker")]
    [InlineData("\"members\": [\"walker\", \"friend\"]", "\"members\": [\"walker\", \"stranger\"]", "companies[0].members", "stranger")]
    [InlineData("\"members\": [\"walker\", \"friend\"]", "\"members\": [\"walker\", \"friend\", \"walker\"]", "companies[0].members", "already in the company")]
    [InlineData("\"members\": [\"walker\", \"friend\"]", "\"members\": [\"walker\"]", "friend", "in no company")]
    [InlineData("\"members\": [\"walker\", \"friend\"]", "\"members\": []", "companies[0].members", "at least one")]
    [InlineData("\"at\": \"ashford\"", "\"at\": \"eastmoor\"", "companies[0].at", "eastmoor")]
    [InlineData("\"departure\": \"{date}: {company} set out from {from} for {to}.\",", "", "templates.departure", "companies")]
    [InlineData("\"arrival\": \"{date}: {company} arrive at {place}.\"", "\"arrival\": \"{date}: {company} arrive from {from}.\"", "templates.arrival", "{from}")]
    [InlineData("\"character\": \"walker\"", "\"character\": \"stranger\"", "endConditions[0].character", "stranger")]
    [InlineData("\"place\": \"brookend\"", "\"place\": \"eastmoor\"", "endConditions[0].place", "eastmoor")]
    [InlineData("{character} has reached {place}", "{company} has reached {place}", "endConditions[0].template", "{company}")]
    public void InvalidCharactersCompaniesAndGoalsAreRejectedWithTheirLocation(string valid, string invalid, string expectedLocation, string expectedReason)
    {
        string json = TestScenario.TravelJson(walkerGoes: "coldwell", ends: TestScenario.Reaches("walker", "brookend") + ",");
        Assert.Contains(valid, json, StringComparison.Ordinal);

        var e = Assert.Throws<ScenarioException>(
            () => TestScenario.Load(json.Replace(valid, invalid, StringComparison.Ordinal), TestScenario.TravelMap));

        Assert.Contains("scenario.json", e.Message, StringComparison.Ordinal);
        Assert.Contains(expectedLocation, e.Message, StringComparison.Ordinal);
        Assert.Contains(expectedReason, e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void CharactersAndCompaniesNeedAMapForTheirPlaces()
    {
        string json = TestScenario.TravelJson(walkerGoes: "coldwell").Replace("\"map\": \"map.json\",", "", StringComparison.Ordinal);

        var e = Assert.Throws<ScenarioException>(() => TestScenario.Load(json));

        Assert.Contains("characters[0].goals[0].place", e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AScenarioWithoutEndConditionsNeedsTheClosingEntryOfTheStallRule()
    {
        string json = TestScenario.Json(start: "23 September 3018", end: "30 October 3018");
        int start = json.IndexOf("\"endConditions\": [", StringComparison.Ordinal) + "\"endConditions\": ".Length;
        int end = json.LastIndexOf(']');

        var e = Assert.Throws<ScenarioException>(() => TestScenario.Load(json[..(start + 1)] + json[end..]));

        Assert.Contains("endingRule.templates.undecided", e.Message, StringComparison.Ordinal);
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
