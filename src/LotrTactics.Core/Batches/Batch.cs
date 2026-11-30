using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;

namespace LotrTactics.Core.Batches;

/// <summary>
/// Batch runs (design §12): one scenario played once for every seed in a range, and tallied into a
/// <see cref="BatchReport"/>. This is how anchor probabilities, goal weights and the fate budget get tuned.
/// </summary>
public static class Batch
{
    /// <summary>Plays <paramref name="scenario"/> to its end once for each seed in <paramref name="seeds"/>, in seed order.</summary>
    public static BatchReport Complete(Scenario scenario, SeedRange seeds) =>
        Complete(scenario, seeds, seed => Run.Complete(scenario, seed));

    /// <summary>
    /// Plays one run of <paramref name="scenario"/> for each seed in <paramref name="seeds"/> with
    /// <paramref name="play"/>, in seed order, and tallies them. This is for runs that depend on more than the scenario
    /// and the seed, such as fate placements. The runs are played one after another and combined in seed order, so the
    /// same inputs always give the same report (ADR-0004).
    /// </summary>
    /// <param name="play">Plays the run of the scenario for a seed to its end.</param>
    /// <exception cref="InvalidOperationException"><paramref name="play"/> gave a run that is not over, or of another seed.</exception>
    public static BatchReport Complete(Scenario scenario, SeedRange seeds, Func<ulong, Run> play)
    {
        ArgumentNullException.ThrowIfNull(scenario);
        ArgumentNullException.ThrowIfNull(seeds);
        ArgumentNullException.ThrowIfNull(play);

        var rolled = new int[scenario.Anchors.Count];
        var fired = new int[scenario.Anchors.Count];
        var endings = scenario.EndConditions.Select(c => new Ending(c.Id)).ToList();
        foreach (ulong seed in seeds.InOrder())
        {
            var run = play(seed);
            if (!run.IsOver || run.Seed != seed)
            {
                throw new InvalidOperationException(
                    $"A batch needs the finished run of seed {seed}, but was given the {(run.IsOver ? "finished" : "unfinished")} run of seed {run.Seed}.");
            }

            foreach (var roll in run.AnchorRolls)
            {
                int index = IndexOf(scenario, roll.Anchor);
                rolled[index]++;
                if (roll.Fired)
                {
                    fired[index]++;
                }
            }

            string endedBy = run.EndedBy!;
            var ending = endings.Find(e => string.Equals(e.Id, endedBy, StringComparison.Ordinal));
            if (ending is null)
            {
                ending = new Ending(endedBy);
                endings.Add(ending);
            }

            ending.Runs++;
            ending.FirstSeed ??= seed;
        }

        return new BatchReport(
            scenario.Name,
            seeds,
            [.. scenario.Anchors.Select((a, i) => new AnchorTally(a.Id, a.Name, rolled[i], fired[i]))],
            [.. endings.Select(e => new EndingTally(e.Id, e.Runs, e.FirstSeed))]);
    }

    private static int IndexOf(Scenario scenario, string anchor)
    {
        for (int i = 0; i < scenario.Anchors.Count; i++)
        {
            if (string.Equals(scenario.Anchors[i].Id, anchor, StringComparison.Ordinal))
            {
                return i;
            }
        }

        throw new KeyNotFoundException($"The scenario has no anchor '{anchor}'.");
    }

    private sealed class Ending(string id)
    {
        public string Id { get; } = id;

        public int Runs { get; set; }

        public ulong? FirstSeed { get; set; }
    }
}
