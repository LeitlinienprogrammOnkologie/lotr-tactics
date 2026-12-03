using LotrTactics.Core.Runs;

namespace LotrTactics.Core.Batches;

/// <summary>
/// What a batch tallies of one run, which has ended or is stopped at its verdict (<see cref="Run.CompleteToVerdict"/>):
/// everything the report needs to know of it, and no more. It is plain data, so that a run played in another process can be
/// handed over (ADR-0004, amended December 2026).
/// </summary>
/// <param name="EndedBy">How the run ended, as <see cref="Run.EndedBy"/> gives it, or null if it was stopped at its verdict.</param>
/// <param name="Verdict">
/// The id of the run's verdict (<see cref="Run.Verdict"/>): that of a verdict condition, or of the ending that gave it. Null
/// if it has none.
/// </param>
/// <param name="Rolled">The anchors that rolled, in the order they did.</param>
/// <param name="Fired">Of <paramref name="Rolled"/>, those that fired.</param>
/// <param name="CapturedPlaces">The places that changed owner, each once.</param>
/// <param name="BrokenArmies">The armies that were broken in battle, or removed by an anchor, each once.</param>
/// <param name="RemovedArmies">Of <paramref name="BrokenArmies"/>, those an anchor removed.</param>
/// <param name="Incidents">The incidents that happened, each once.</param>
/// <param name="Factions">Where each faction stood at the end, or at the verdict the run was stopped at, in scenario order.</param>
public sealed record BatchedRun(
    ulong Seed,
    string? EndedBy,
    string? Verdict,
    IReadOnlyList<string> Rolled,
    IReadOnlyList<string> Fired,
    IReadOnlyList<string> CapturedPlaces,
    IReadOnlyList<string> BrokenArmies,
    IReadOnlyList<string> RemovedArmies,
    IReadOnlyList<string> Incidents,
    IReadOnlyList<BatchedFaction> Factions)
{
    /// <summary>What a batch tallies of <paramref name="run"/>.</summary>
    /// <exception cref="InvalidOperationException"><paramref name="run"/> is neither over nor stopped at its verdict.</exception>
    public static BatchedRun Of(Run run)
    {
        ArgumentNullException.ThrowIfNull(run);
        // Stopped at its verdict, a run has only moved on to the day after it.
        if (run.IsOver ? run.DaysPlayedOn > 0 : run.Verdict?.Tick != run.Tick - 1)
        {
            throw new InvalidOperationException(
                $"A batch tallies runs as they stood when they got their verdict or ended, but that of seed {run.Seed} was given on tick {run.Tick}.");
        }

        return new BatchedRun(
            run.Seed,
            run.EndedBy,
            run.Verdict?.Id,
            [.. run.AnchorRolls.Select(r => r.Anchor)],
            [.. run.AnchorRolls.Where(r => r.Fired).Select(r => r.Anchor)],
            Once(run.Captures.Select(c => c.Place)),
            Once(run.BrokenArmies.Select(b => b.Army)),
            Once(run.BrokenArmies.Where(b => b.How == Broken.Removed).Select(b => b.Army)),
            Once(run.Incidents.Select(i => i.Incident)),
            [.. run.Scenario.Factions.Select(f => new BatchedFaction(
                f.Id,
                run.SideOfFaction(f.Id).Id,
                run.DispositionMoved(f.Id),
                run.SideChanges.Any(c => string.Equals(c.Faction, f.Id, StringComparison.Ordinal)),
                run.Successions.Any(s => string.Equals(s.Faction, f.Id, StringComparison.Ordinal))))]);
    }

    private static List<string> Once(IEnumerable<string> ids) => [.. ids.Distinct(StringComparer.Ordinal)];
}

/// <summary>What a batch tallies of one faction in a run (design §5).</summary>
/// <param name="Faction">The faction's id.</param>
/// <param name="Side">The id of the side it was on at the end, or "neutral".</param>
/// <param name="DispositionMoved">Whether its dispositions moved (<see cref="Run.DispositionMoved"/>).</param>
public sealed record BatchedFaction(string Faction, string Side, bool DispositionMoved, bool ChangedSide, bool LeaderSucceeded);
