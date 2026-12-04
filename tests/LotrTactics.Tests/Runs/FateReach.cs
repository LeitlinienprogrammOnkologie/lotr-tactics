using LotrTactics.Core.Batches;
using LotrTactics.Core.Placements;
using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;

namespace LotrTactics.Tests.Runs;

/// <summary>
/// Fate's reach (design §3, §15): how much more or less often an outcome of a scenario comes about when Fate makes given
/// placements, over the two seed ranges the target shares are checked on. Each seed is played with the placements and
/// without, and an anchor's draw is its own, so the two runs differ only by what the placements changed. The runs without
/// any are played once, when they're first needed, so keep one of these for all the plans measured by the same outcome.
/// </summary>
internal sealed class FateReach
{
    /// <summary>Seeds 1 to 1,000, and 1,001 to 2,000.</summary>
    private static readonly SeedRange[] SeedRanges = [new(First: 1, Count: 1000), new(First: 1001, Count: 1000)];

    private readonly Scenario _scenario;
    private readonly Func<Run, bool> _outcome;
    private readonly Func<Run, bool> _settled;
    private readonly Lazy<IReadOnlyList<double>> _without;

    /// <param name="outcome">Whether the outcome has come about in a run, asked once the run has been played as far as it goes.</param>
    /// <param name="settled">
    /// Whether the rest of a run can't change its outcome any more, asked after each day, so that the run is played no
    /// further. Every run is played to its end if this is left out.
    /// </param>
    public FateReach(Scenario scenario, Func<Run, bool> outcome, Func<Run, bool>? settled = null)
    {
        _scenario = scenario;
        _outcome = outcome;
        _settled = settled ?? (_ => false);
        _without = new(() => Shares([]));
    }

    /// <summary>
    /// How often the outcome comes about on each seed range when Fate makes <paramref name="placements"/> in every run,
    /// paid from the scenario's own budget, against how often without any.
    /// </summary>
    public IReadOnlyList<OutcomeShift> With(params Placement[] placements) =>
        [.. Shares(placements).Select((with, i) => new OutcomeShift(SeedRanges[i], _without.Value[i], with))];

    /// <summary>The outcome's share of the runs on each seed range.</summary>
    private IReadOnlyList<double> Shares(Placement[] placements) =>
        [.. SeedRanges.Select(seeds => (double)seeds.InOrder().Count(seed => _outcome(Play(seed, placements))) / seeds.Count)];

    private Run Play(ulong seed, Placement[] placements)
    {
        var run = Run.Start(_scenario, seed, placements);
        while (!run.IsOver && !_settled(run))
        {
            run.SimulateTick();
        }

        return run;
    }
}

/// <summary>How often an outcome came about over <paramref name="Seeds"/>, as a share of the runs, without Fate's placements and with them.</summary>
internal sealed record OutcomeShift(SeedRange Seeds, double Without, double With)
{
    /// <summary>How far the placements moved the share: 0.1 is ten percentage points more often, and -0.1 ten less.</summary>
    public double Shift => With - Without;
}
