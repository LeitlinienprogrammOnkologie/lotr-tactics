using LotrTactics.Core.Placements;
using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;
using LotrTactics.Core.Verdicts;
using LotrTactics.Tests.InventedWorld;
using LotrTactics.Tests.Scenarios;
using static LotrTactics.Tests.Verdicts.VerdictScenario;

namespace LotrTactics.Tests.Runs;

/// <summary>
/// Playing a run on after its ending (design §10, spec P7): it stays ended, and on request it is simulated further, a day at
/// a time, with no ending checked again and Fate closed. How many days it is played on is an input of the run, as Fate's
/// are. The runs are of the Ember War, which the Crown wins on tick 18, unless a test says otherwise.
/// </summary>
public class PlayingOnTests
{
    /// <summary>The same war, ended by a date on tick 5, long before it is decided.</summary>
    private static readonly Scenario CutShort =
        EmberWar.With(json => TestScenario.Replace(json, "\"date\": \"30 Blossom 412\"", "\"date\": \"6 Sowing 412\""));

    [Fact]
    public void ARunPlayedOnGoesOnAsItWouldHaveHadItNotEnded()
    {
        var run = Run.Complete(CutShort, seed: 1);
        Assert.Equal(("out-of-time", 5), (run.EndedBy, run.Tick));

        PlayOn(run, days: 12);

        var uncut = EmberWar.PlayDays(18);
        Assert.Equal(uncut.Chronicle.Entries, run.Chronicle.Entries.Where(e => e.Kind != "ending"));
        Assert.Equal((17, "18 Sowing 412"), (run.Tick, run.Scenario.Calendar.Format(run.Date)));
        Assert.Equal(uncut.Armies.Select(a => (a.Id, a.Strength, a.Morale, a.Position)), run.Armies.Select(a => (a.Id, a.Strength, a.Morale, a.Position)));
        Assert.Equal(("out-of-time", 12), (run.EndedBy, run.DaysPlayedOn));
    }

    [Fact]
    public void NoEndingIsCheckedAgainSoTheRunStaysEndedAsItWas()
    {
        // The stall rule waits 30 days after the last change of state, and the date end condition comes on tick 59.
        var run = EmberWar.Play();

        PlayOn(run, days: 60);

        Assert.Equal(("crown-wins", true, 78), (run.EndedBy, run.IsOver, run.Tick));
        Assert.Equal(18, Assert.Single(run.Chronicle.Entries, e => e.Kind == "ending").Tick);
        Assert.Throws<InvalidOperationException>(run.SimulateTick);
    }

    [Fact]
    public void FateIsClosedSoWhatSheGaveForLaterDoesNothingAndSheCannotActAgain()
    {
        // The run ends on 30 October, tick 37. Two anchors certain to fire come due in November: Fate has put 30 points
        // against the first, and meant to put 20 against the second on tick 40.
        string json = TestScenario.Replace(
            EffectScenario.Json(), "\"endConditions\": [", "\"fate\": { \"budget\": 12, \"costPer10Points\": 1 },\n  \"endConditions\": [");
        var scenario = EffectScenario.Load(json, TestScenario.On("5 November 3018", "first"), TestScenario.On("6 November 3018", "second"));
        var run = Run.Complete(scenario, seed: 1, [new Placement("first", -30, Tick: 2), new Placement("second", -20, Tick: 40)]);

        PlayOn(run, days: 10);

        Assert.Equal([("first", 1.0), ("second", 1.0)], run.AnchorRolls.Select(r => (r.Anchor, r.Probability)));
        Assert.Equal([PlacementState.Locked, PlacementState.TooLate], run.Fate.Placements.Select(p => p.State));
        Assert.Equal((9m, 3m, 0m), (run.Fate.Free, run.Fate.Locked, run.Fate.Spent));
        var closed = Assert.Throws<InvalidOperationException>(() => run.Place("first", +10));
        Assert.Contains("ended on tick 37 (deadline)", closed.Message, StringComparison.Ordinal);
        Assert.Throws<InvalidOperationException>(() => run.Withdraw("first"));
    }

    [Fact]
    public void AWarThatEndedUndecidedCanStillBeDecidedAsTheRunIsPlayedOn()
    {
        var scenario = EffectScenario.Load(WithVerdicts(EffectScenario.Json(), Verdict("late", "evil", From("2 November 3018"))));
        var run = Run.Complete(scenario, seed: 1);
        Assert.Null(run.Verdict);

        PlayOn(run, days: 5);

        Assert.Equal((new Verdict("late", TestSides.Evil, Tick: 39), "deadline"), (run.Verdict, run.EndedBy));
        Assert.Equal(["2 November 3018: late decides the war."], Recorded(run));
    }

    [Fact]
    public void ARunThatIsNotOverCannotBePlayedOn()
    {
        var run = EmberWar.PlayDays(4);

        Assert.Throws<InvalidOperationException>(run.PlayOn);

        Assert.Equal((4, 0), (run.Tick, run.DaysPlayedOn));
    }

    [Fact]
    public void ARunIsReplayedExactlyWithItsInputsAndTheDaysItWasPlayedOn()
    {
        for (ulong seed = 1; seed <= 20; seed++)
        {
            var played = Run.Start(GoldenRuns.HelmsDeep.Scenario, seed);
            played.SimulateTicks(1);
            played.Place("huorns-gather", +20);
            while (!played.IsOver)
            {
                played.SimulateTick();
            }

            PlayOn(played, days: 15);

            var replayed = Run.Complete(played.Scenario, seed, played.FateInputs, played.DaysPlayedOn);

            Assert.Equal(15, replayed.DaysPlayedOn);
            Assert.Equal(played.Chronicle.Entries, replayed.Chronicle.Entries);
            Assert.Equal(played.AnchorRolls, replayed.AnchorRolls);
            Assert.Equivalent(played.Snapshot(), replayed.Snapshot(), strict: true);
        }
    }

    private static void PlayOn(Run run, int days)
    {
        for (int day = 0; day < days; day++)
        {
            run.PlayOn();
        }
    }
}
