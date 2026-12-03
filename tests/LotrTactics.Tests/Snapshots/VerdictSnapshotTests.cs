using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;
using LotrTactics.Core.Snapshots;
using LotrTactics.Tests.Runs;
using static LotrTactics.Tests.Verdicts.VerdictScenario;

namespace LotrTactics.Tests.Snapshots;

/// <summary>
/// The verdict in a run's snapshot (design §10, spec "Verdicts"): what decided the war, for which side and on which tick,
/// and nothing at all until a run has one. The scenario is an <see cref="EffectScenario"/> decided on 25 September 3018.
/// </summary>
public class VerdictSnapshotTests
{
    private static Scenario Scenario { get; } =
        EffectScenario.Load(WithVerdicts(EffectScenario.Json(), Verdict("decided", "evil", From("25 September 3018"))));

    [Fact]
    public void ASnapshotHoldsTheVerdictFromTheDayItIsRecordedAndReadsBackAsItWasWritten()
    {
        var run = Run.Start(Scenario, seed: 1);
        run.SimulateTicks(3);

        var decided = run.Snapshot();
        run.SimulateTicks(3);

        Assert.Equal(new VerdictSnapshot("decided", "evil", Tick: 2), decided.Verdict);
        Assert.Equal(decided.Verdict, run.Snapshot().Verdict);
        Assert.Contains("\"verdict\":{\"id\":\"decided\",\"side\":\"evil\",\"tick\":2}", RunJson.Write(decided), StringComparison.Ordinal);
        Assert.Equivalent(decided, RunJson.ReadSnapshot(RunJson.Write(decided)), strict: true);
    }

    [Fact]
    public void ASnapshotOfAnUndecidedRunSaysNothingOfAVerdict()
    {
        var run = Run.Start(Scenario, seed: 1);
        run.SimulateTicks(2);

        var undecided = run.Snapshot();

        Assert.Null(undecided.Verdict);
        Assert.DoesNotContain("verdict", RunJson.Write(undecided), StringComparison.OrdinalIgnoreCase);
        Assert.Equivalent(undecided, RunJson.ReadSnapshot(RunJson.Write(undecided)), strict: true);
    }
}
