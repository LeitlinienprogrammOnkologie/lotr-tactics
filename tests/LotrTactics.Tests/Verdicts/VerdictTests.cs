using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;
using LotrTactics.Core.Verdicts;
using LotrTactics.Tests.Items;
using LotrTactics.Tests.Runs;
using LotrTactics.Tests.Scenarios;
using LotrTactics.Tests.Sway;
using static LotrTactics.Tests.Verdicts.VerdictScenario;

namespace LotrTactics.Tests.Verdicts;

/// <summary>
/// A run's verdict (design §10, ADR-0003, amended): the first verdict condition to hold decides the war for its side, and
/// the run plays on to its ending. The scenarios are <see cref="EffectScenario"/>s unless a test says otherwise: the
/// walkers (the walker and the friend, on the good side) wait at Ashford, the riders (evil) at Coldwell and the guard at
/// Dunmere, and the run ends on 30 October 3018. The walker holds the map.
/// </summary>
public class VerdictTests
{
    private const string MapDestroyed = """{ "kind": "itemDestruction", "item": "map", "destroyed": true }""";

    private static readonly string Unmaking = TestScenario.On("25 September 3018", "unmaking", """{ "kind": "destroyItem", "item": "map" }""");

    [Fact]
    public void AVerdictIsRecordedOnTheDayItsConditionsHoldAsAnEntryKnownToEveryFactionAndTheRunPlaysOnToItsEnding()
    {
        var run = Run.Start(Load([Verdict("map-unmade", "good", MapDestroyed)], Unmaking), seed: 1);

        run.SimulateTicks(2);
        Assert.Null(run.Verdict);

        run.SimulateTick();
        Assert.Equal(new Verdict("map-unmade", TestSides.Good, Tick: 2), run.Verdict);
        var entry = run.Chronicle.Entries[^1];
        Assert.Equal((2, "25 September 3018: map-unmade decides the war.", "verdict"), (entry.Tick, entry.Text, entry.Kind));
        Assert.Equal(["travellers", "hunters"], entry.KnownTo);
        Assert.False(run.IsOver);

        PlayOut(run);
        Assert.Equal(("deadline", 37), (run.EndedBy, run.Tick));
        Assert.Equal(new Verdict("map-unmade", TestSides.Good, Tick: 2), run.Verdict);
    }

    [Fact]
    public void TheFirstInScenarioOrderOfThoseThatHoldOnTheDayIsRecordedAndNoneThatHoldsLaterChangesIt()
    {
        var run = Run.Complete(
            Load([
                Verdict("later", "good", From("27 September 3018")),
                Verdict("second", "evil", From("25 September 3018")),
                Verdict("third", "good", From("25 September 3018")),
            ]),
            seed: 1);

        Assert.Equal(new Verdict("second", TestSides.Evil, Tick: 2), run.Verdict);
        Assert.Equal(["25 September 3018: second decides the war."], Recorded(run));
    }

    [Fact]
    public void AllOfAVerdictsConditionsMustHoldOnTheSameDay()
    {
        var run = Run.Complete(
            Load(
                [
                    Verdict("too-late", "evil", MapDestroyed + """, { "kind": "dateWindow", "to": "24 September 3018" }"""),
                    Verdict("long-after", "good", MapDestroyed + ", " + From("1 October 3018")),
                ],
                Unmaking),
            seed: 1);

        Assert.Equal(new Verdict("long-after", TestSides.Good, Tick: 8), run.Verdict);
    }

    [Fact]
    public void AVerdictCanAskWhetherAnAnchorHasFiredOrNot()
    {
        var run = Run.Complete(
            Load(
                [
                    Verdict("unmaking-missed", "evil", """{ "kind": "notFired", "anchor": "unmaking" }, """ + From("25 September 3018")),
                    Verdict("unmaking-done", "good", """{ "kind": "fired", "anchor": "unmaking" }"""),
                ],
                Unmaking),
            seed: 1);

        Assert.Equal(new Verdict("unmaking-done", TestSides.Good, Tick: 2), run.Verdict);
    }

    [Fact]
    public void AVerdictSeesWhatTheSwayPhaseHasDoneThatDayWhichAnchorsSeeTheNextDay()
    {
        // In a SwayScenario, the corrupted warden pulls the West inside ±30 at the end of 25 September, tick 2, after that
        // day's anchors rolled.
        string wavering = SwayScenario.OnSide(SwayScenario.West, "neutral");
        var run = Run.Complete(
            SwayScenario.Load(
                WithVerdicts(
                    SwayScenario.WithSway(SwayScenario.Led(SwayScenario.Json(west: 80), SwayScenario.West), "\"leaderPull\": 20"),
                    Verdict("west-wavers", "evil", wavering)),
                SwayScenario.Anchor("fall", SwayScenario.Corrupt("warden", "evil")),
                SwayScenario.Anchor("wavering", "", preconditions: wavering)),
            seed: 1);

        Assert.Equal(new Verdict("west-wavers", TestSides.Evil, Tick: 2), run.Verdict);
        Assert.Equal(3, run.AnchorRolls.Single(r => r.Anchor == "wavering").Tick);
    }

    [Fact]
    public void AVerdictOnTheDayAnEndConditionEndsTheRunComesBeforeTheEnding()
    {
        var run = Run.Complete(Load([Verdict("last-day", "evil", From("30 October 3018"))]), seed: 1);

        Assert.Equal((new Verdict("last-day", TestSides.Evil, Tick: 37), "deadline"), (run.Verdict, run.EndedBy));
        Assert.Equal(
            ["30 October 3018: last-day decides the war.", "30 October 3018: the deadline passes."],
            run.Chronicle.Entries.TakeLast(2).Select(e => e.Text));
    }

    [Fact]
    public void AnEndConditionGivesNoVerdict()
    {
        var run = Run.Complete(Load([Verdict("map-unmade", "good", MapDestroyed)]), seed: 1);

        Assert.Equal("deadline", run.EndedBy);
        Assert.Null(run.Verdict);
    }

    [Fact]
    public void FateCanPlaceOnceTheVerdictIsRecordedAndChangeTheAftermathButNotTheVerdict()
    {
        // The verdict comes on 25 September, and an anchor certain to fire rolls on 1 October. Three days after the verdict
        // Fate puts 30 points against it, and it rolls at 0.7.
        string json = TestScenario.Replace(
            WithVerdicts(EffectScenario.Json(), Verdict("decided", "good", From("25 September 3018"))),
            "\"endConditions\": [",
            "\"fate\": { \"budget\": 12, \"costPer10Points\": 1 },\n  \"endConditions\": [");
        var run = Run.Start(EffectScenario.Load(json, TestScenario.On("1 October 3018", "reckoning")), seed: 1);
        run.SimulateTicks(5);
        Assert.NotNull(run.Verdict);

        run.Place("reckoning", -30);
        PlayOut(run);

        Assert.Equal((8, 0.7), run.AnchorRolls.Select(r => (r.Tick, r.Probability)).Single());
        Assert.Equal((3m, new Verdict("decided", TestSides.Good, Tick: 2)), (run.Fate.Spent, run.Verdict));
    }

    [Fact]
    public void WhenTheEndingRuleLeavesOneSideStandingBeforeAnyConditionHeldTheVerdictIsThatSidesAndItsEndingsEntryTellsIt()
    {
        // The rider, alone on the evil side, gives up for good on 25 September, and the last stand closes the next day.
        var run = Run.Complete(LoadToTheLastSide([Verdict("map-unmade", "evil", MapDestroyed)], GivingUp("rider")), seed: 1);

        Assert.Equal(("good-wins", 3), (run.EndedBy, run.Tick));
        Assert.Equal(new Verdict("good-wins", TestSides.Good, Tick: 3), run.Verdict);
        Assert.Empty(Recorded(run));
        Assert.Equal("26 September 3018: the good side wins.", run.Chronicle.Entries[^1].Text);
    }

    [Fact]
    public void TheEndingRuleDoesNotChangeAVerdictRecordedBeforeItEvenOnTheSameDay()
    {
        // The evil side falls on 26 September, and the good side is left standing.
        var run = Run.Complete(LoadToTheLastSide([Verdict("too-dear", "evil", From("26 September 3018"))], GivingUp("rider")), seed: 1);

        Assert.Equal(("good-wins", new Verdict("too-dear", TestSides.Evil, Tick: 3)), (run.EndedBy, run.Verdict));
    }

    [Fact]
    public void ADrawGivesNoVerdict()
    {
        var run = Run.Complete(
            LoadToTheLastSide([Verdict("map-unmade", "evil", MapDestroyed)], GivingUp("rider", "walker", "friend", "champion")), seed: 1);

        Assert.Equal("draw", run.EndedBy);
        Assert.Null(run.Verdict);
    }

    [Fact]
    public void AScenarioWithoutVerdictsRecordsNoneWhenOneSideIsLeftStanding()
    {
        var run = Run.Complete(LoadToTheLastSide([], GivingUp("rider")), seed: 1);

        Assert.Equal("good-wins", run.EndedBy);
        Assert.Null(run.Verdict);
    }

    private static Scenario Load(string[] verdicts, params string[] anchors) =>
        EffectScenario.Load(WithVerdicts(EffectScenario.Json(ItemScenario.Item("map", holder: "walker")), verdicts), anchors);

    /// <summary>The same scenario, where a side's last stand lasts one day, so that the ending rule can end the run.</summary>
    private static Scenario LoadToTheLastSide(string[] verdicts, params string[] anchors)
    {
        string json = EffectScenario.Json(ItemScenario.Item("map", holder: "walker"));
        json = TestScenario.Replace(json, TestScenario.Sides, TestScenario.SidesJson(goodWins: true, evilWins: true));
        json = TestScenario.Replace(
            json,
            "\"endConditions\": [",
            """
            "endingRule": { "lastStandDays": 1, "templates": { "draw": "{date}: no side is left." } },
              "endConditions": [
            """);
        return EffectScenario.Load(verdicts.Length == 0 ? json : WithVerdicts(json, verdicts), anchors);
    }

    /// <summary>An anchor on which each of <paramref name="characters"/> gives up for good, on 25 September 3018, tick 2.</summary>
    private static string GivingUp(params string[] characters) =>
        TestScenario.On(
            "25 September 3018",
            "despair",
            [.. characters.Select(c => $$"""{ "kind": "changeState", "character": "{{c}}", "state": "gaveUp", "permanent": true }""")]);

    private static void PlayOut(Run run)
    {
        while (!run.IsOver)
        {
            run.SimulateTick();
        }
    }
}
