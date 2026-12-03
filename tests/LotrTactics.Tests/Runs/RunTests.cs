using LotrTactics.Core.Chronicles;
using LotrTactics.Core.Runs;
using LotrTactics.Tests.Scenarios;

namespace LotrTactics.Tests.Runs;

public class RunTests
{
    [Fact]
    public void TheChronicleOpensWithTheStartEntryOnTheStartDate()
    {
        var run = Run.Start(TestScenario.Load(TestScenario.Json(start: "29 September 3018", end: "2 October 3018")), seed: 1);

        Assert.Equal(new ChronicleEntry(0, "29 September 3018", "29 September 3018: the run starts.") { Kind = "start" }, Assert.Single(run.Chronicle.Entries));
        Assert.Equal(0, run.Tick);
        Assert.False(run.IsOver);
    }

    [Fact]
    public void TheRunEndsOnTheDayTheDateEndConditionNamesAndClosesTheChronicleWithItsEntry()
    {
        var run = Run.Complete(TestScenario.Load(TestScenario.Json(start: "29 September 3018", end: "2 October 3018")), seed: 1);

        Assert.True(run.IsOver);
        Assert.Equal("deadline", run.EndedBy);
        Assert.Equal(3, run.Tick);
        Assert.Equal(
            [
                new ChronicleEntry(0, "29 September 3018", "29 September 3018: the run starts.") { Kind = "start" },
                new ChronicleEntry(3, "2 October 3018", "2 October 3018: the deadline passes.") { Kind = "ending" },
            ],
            run.Chronicle.Entries);
    }

    [Fact]
    public void TicksCrossTheExtraDaysAtTheTurnOfTheYear()
    {
        var run = Run.Complete(TestScenario.Load(TestScenario.Json(start: "30 December 3018", end: "1 January 3019")), seed: 1);

        Assert.Equal(3, run.Tick);
        Assert.Equal("1 January 3019: the deadline passes.", run.Chronicle.Entries[^1].Text);
    }

    [Fact]
    public void WhenEndConditionsHoldOnTheSameTickTheFirstListedEndsTheRun()
    {
        string json = $$"""
            {
              "name": "Two deadlines",
              "calendar": "{{TestScenario.ShireCalendar}}",
              "start": "29 September 3018",
              {{TestScenario.Sides}}
              "templates": { "start": "{date}: start." },
              "endConditions": [
                { "kind": "date", "id": "late", "date": "5 October 3018", "template": "{date}: late." },
                { "kind": "date", "id": "first", "date": "1 October 3018", "template": "{date}: first." },
                { "kind": "date", "id": "second", "date": "1 October 3018", "template": "{date}: second." }
              ]
            }
            """;

        var run = Run.Complete(TestScenario.Load(json), seed: 1);

        Assert.Equal("first", run.EndedBy);
        Assert.Equal(["29 September 3018: start.", "1 October 3018: first."], run.Chronicle.Entries.Select(e => e.Text));
    }

    [Fact]
    public void ARunCanBeSimulatedOneTickAtATime()
    {
        var run = Run.Start(TestScenario.Load(TestScenario.Json(start: "29 September 3018", end: "1 October 3018")), seed: 1);

        run.SimulateTick();
        Assert.Equal((1, false), (run.Tick, run.IsOver));
        Assert.Equal("30 September 3018", run.Scenario.Calendar.Format(run.Date));

        run.SimulateTick();
        Assert.Equal((2, false), (run.Tick, run.IsOver));
        Assert.Equal("1 October 3018", run.Scenario.Calendar.Format(run.Date));

        run.SimulateTick();
        Assert.Equal((2, true), (run.Tick, run.IsOver));
        Assert.Throws<InvalidOperationException>(run.SimulateTick);
    }
}
