using LotrTactics.Core.Batches;
using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.InventedWorld;
using LotrTactics.Tests.Runs;
using LotrTactics.Tests.Scenarios;
using static LotrTactics.Tests.Verdicts.VerdictScenario;

namespace LotrTactics.Tests.Batches;

/// <summary>
/// A batch stops each run at its verdict, since playing on cannot change it, unless it is asked for the aftermath, and
/// tallies the verdicts of a scenario that lists any (design §10, §12). Unless a test says otherwise, the scenario is an
/// <see cref="EffectScenario"/> whose omen comes on the first day in half of the runs and decides the war that day, with an
/// anchor certain to fire on 1 October and a date that ends the run on 30 October.
/// </summary>
public class BatchVerdictTests
{
    private static readonly SeedRange Seeds = new(First: 1, Count: 40);

    private static readonly Scenario Omen = EffectScenario.Load(
        WithVerdicts(
            EffectScenario.Json(),
            Verdict("never", "good", From("1 January 3019")),
            Verdict("foretold", "evil", """{ "kind": "fired", "anchor": "omen" }""")),
        EffectScenario.Anchor("omen", "").Replace("\"probability\": 1", "\"probability\": 0.5", StringComparison.Ordinal),
        TestScenario.On("1 October 3018", "reckoning"));

    /// <summary>The seeds whose run of <see cref="Omen"/> is decided.</summary>
    private static List<ulong> Foretold => [.. Seeds.InOrder().Where(seed => Run.Complete(Omen, seed).AnchorRolls[0].Fired)];

    [Fact]
    public void ABatchStopsEachRunAtItsVerdictAndCountsApartThoseThatHadNotEnded()
    {
        var foretold = Foretold;
        Assert.InRange(foretold.Count, 1, Seeds.Count - 1);

        var report = Batch.Complete(Omen, Seeds);

        Assert.Equal(new StoppedTally(foretold.Count, foretold[0]), report.Stopped);
        Assert.Equal([("deadline", Seeds.Count - foretold.Count)], report.Endings.Select(e => (e.Ending, e.Runs)));
        Assert.Equal([("omen", Seeds.Count), ("reckoning", Seeds.Count - foretold.Count)], report.Anchors.Select(a => (a.Anchor, a.Rolled)));
    }

    [Fact]
    public void EveryVerdictConditionIsTalliedInScenarioOrderAndLastTheRunsWithNoVerdict()
    {
        var foretold = Foretold;
        var undecided = Seeds.InOrder().Except(foretold).ToList();

        Assert.Equal(
            [
                new VerdictTally("never", TestSides.Good, Runs: 0, FirstSeed: null),
                new VerdictTally("foretold", TestSides.Evil, foretold.Count, foretold[0]),
                new VerdictTally(Verdict: null, Side: null, undecided.Count, undecided[0]),
            ],
            Batch.Complete(Omen, Seeds).Verdicts);
    }

    [Fact]
    public void ABatchAskedForTheAftermathPlaysEachRunToItsEndAndTalliesTheSameVerdicts()
    {
        var report = Batch.Complete(Omen, Seeds, seed => Run.Complete(Omen, seed));

        Assert.Null(report.Stopped);
        Assert.Equal([new EndingTally("deadline", Seeds.Count, FirstSeed: 1)], report.Endings);
        Assert.Equal([("omen", Seeds.Count), ("reckoning", Seeds.Count)], report.Anchors.Select(a => (a.Anchor, a.Rolled)));
        Assert.Equal(Batch.Complete(Omen, Seeds).Verdicts, report.Verdicts);
    }

    [Fact]
    public void TheEndingRulesVerdictsAreTalliedByTheirEndingsAfterTheScenariosOwn()
    {
        // The Ember War with a lamp only the Cinderwaste's fires can destroy, so that the Crown wins only as the last side
        // standing. That gives the verdict and the ending at once, so the run is over and not stopped.
        var scenario = EmberWar.With(json => TestScenario.Replace(
            json,
            """{ "kind": "restrictedDestruction", "place": "quillmere" }""",
            """{ "kind": "restrictedDestruction", "place": "cinderwaste" }"""));

        var report = Batch.Complete(scenario, new SeedRange(First: 1, Count: 1));

        Assert.Equal(
            [
                new VerdictTally("horde-broken", EmberWar.Crown, Runs: 0, FirstSeed: null),
                new VerdictTally("lighthouse-dark", EmberWar.Ashen, Runs: 0, FirstSeed: null),
                new VerdictTally("crown-wins", EmberWar.Crown, Runs: 1, FirstSeed: 1),
                new VerdictTally(Verdict: null, Side: null, Runs: 0, FirstSeed: null),
            ],
            report.Verdicts);
        Assert.Null(report.Stopped);
        Assert.Equal([("out-of-time", 0), ("crown-wins", 1)], report.Endings.Select(e => (e.Ending, e.Runs)));
    }

    [Fact]
    public void AScenarioWithoutVerdictsHasNoneToTallyAndItsRunsArePlayedToTheirEnds()
    {
        var report = Batch.Complete(EffectScenario.Load(EffectScenario.Json(), TestScenario.On("1 October 3018", "reckoning")), new SeedRange(First: 1, Count: 3));

        Assert.Empty(report.Verdicts);
        Assert.Null(report.Stopped);
        Assert.Equal(
            """
            Encounter test: 3 runs, seeds 1 to 3

            Anchor      Rolled       Fired        Name
            reckoning   3 (100.0%)   3 (100.0%)   the reckoning

            Ending     Runs         First seed
            deadline   3 (100.0%)   1

            """.ReplaceLineEndings("\n"),
            report.ToText());
    }

    [Fact]
    public void ABatchTakesNoRunPlayedPastItsVerdictButNotToItsEndAndNonePlayedOnPastItsEnd()
    {
        var one = new SeedRange(First: 1, Count: 1);

        Assert.Throws<InvalidOperationException>(() => Batch.Complete(EmberWar.Scenario, one, _ =>
        {
            var run = Run.CompleteToVerdict(EmberWar.Scenario, 1, []);
            run.SimulateTick();
            return run;
        }));
        Assert.Throws<InvalidOperationException>(() => Batch.Complete(EmberWar.Scenario, one, _ => Run.Complete(EmberWar.Scenario, 1, [], daysPlayedOn: 1)));
    }
}
