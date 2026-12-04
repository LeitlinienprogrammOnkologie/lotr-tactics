using LotrTactics.Core.Factions;
using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;

namespace LotrTactics.Core.Batches;

/// <summary>
/// Batch runs (design §12): one scenario played once for every seed in a range, and tallied into a
/// <see cref="BatchReport"/>. This is how anchor probabilities, goal weights, battle values and the fate budget get
/// tuned.
/// </summary>
public static class Batch
{
    /// <summary>
    /// Plays <paramref name="scenario"/> once for each seed in <paramref name="seeds"/>, in seed order, each run to its verdict,
    /// since playing on cannot change that, or to its end if nothing decides its war (design §10).
    /// </summary>
    public static BatchReport Complete(Scenario scenario, SeedRange seeds) =>
        Complete(scenario, seeds, seed => Run.CompleteToVerdict(scenario, seed, []));

    /// <summary>
    /// Plays one run of <paramref name="scenario"/> for each seed in <paramref name="seeds"/> with
    /// <paramref name="play"/>, in seed order, and tallies them. This is for runs that depend on more than the scenario
    /// and the seed, such as fate placements, and for the aftermath. The runs are played one after another and combined in
    /// seed order, so the same inputs always give the same report (ADR-0004).
    /// </summary>
    /// <param name="play">
    /// Plays the run of the scenario for a seed to its verdict (<see cref="Run.CompleteToVerdict"/>), or to its end to have
    /// the aftermath too.
    /// </param>
    /// <exception cref="InvalidOperationException">
    /// <paramref name="play"/> gave a run that is neither over nor stopped at its verdict, or of another seed.
    /// </exception>
    public static BatchReport Complete(Scenario scenario, SeedRange seeds, Func<ulong, Run> play) =>
        Report(scenario, seeds, Play(seeds, play));

    /// <summary>
    /// Plays one run for each seed in <paramref name="seeds"/> with <paramref name="play"/>, in seed order, each when it is
    /// asked for, and gives what a batch tallies of it. <see cref="Report"/> tallies them, in this process or another.
    /// </summary>
    /// <param name="play">Plays the run of the scenario for a seed to its verdict or to its end, as for <see cref="Complete(Scenario, SeedRange, Func{ulong, Run})"/>.</param>
    /// <exception cref="InvalidOperationException"><paramref name="play"/> gave a run that is neither over nor stopped at its verdict.</exception>
    public static IEnumerable<BatchedRun> Play(SeedRange seeds, Func<ulong, Run> play)
    {
        ArgumentNullException.ThrowIfNull(seeds);
        ArgumentNullException.ThrowIfNull(play);
        return seeds.InOrder().Select(seed => BatchedRun.Of(play(seed)));
    }

    /// <summary>
    /// Tallies <paramref name="runs"/> of <paramref name="scenario"/>: one for each seed in <paramref name="seeds"/>, in
    /// seed order. The report depends on nothing else, so it is the same whichever process played which run (ADR-0004,
    /// amended December 2026).
    /// </summary>
    /// <exception cref="InvalidOperationException"><paramref name="runs"/> does not give the run of the next seed.</exception>
    public static BatchReport Report(Scenario scenario, SeedRange seeds, IEnumerable<BatchedRun> runs)
    {
        ArgumentNullException.ThrowIfNull(scenario);
        ArgumentNullException.ThrowIfNull(seeds);
        ArgumentNullException.ThrowIfNull(runs);

        var rolled = new int[scenario.Anchors.Count];
        var fired = new int[scenario.Anchors.Count];
        var endings = scenario.EndConditions.Select(c => new Tally(c.Id)).ToList();
        var stopped = new Tally("");
        var verdicts = scenario.Verdicts.Select(v => new Tally(v.Id)).ToList();
        var undecided = new Tally("");
        var brokenArmies = scenario.FieldedArmies.Select(a => new Tally(a.Id, a.Name)).ToList();
        // Only armies take places, so a scenario that fields none has no captures to tally, and reports as it always did.
        var captures = brokenArmies.Count > 0 ? scenario.Map.Places.Select(p => new Tally(p.Id, p.Name)).ToList() : [];
        var sides = scenario.Factions.Select(f => new SideCount(f.Id, f.Name, scenario.Sides.Declared)).ToList();
        // A scenario where no faction has a leader or moves has no sides worth tallying, and reports as it always did.
        bool sidesTallied = scenario.Factions.Any(f => f.Leader is not null);
        var incidents = scenario.Incidents.Incidents.Select(i => new Tally(i.Id, i.Name)).ToList();
        using var inOrder = runs.GetEnumerator();
        foreach (ulong seed in seeds.InOrder())
        {
            var run = inOrder.MoveNext() ? inOrder.Current : null;
            if (run?.Seed != seed)
            {
                throw new InvalidOperationException(
                    $"A batch needs the run of seed {seed}, but was given {(run is null ? "no more runs" : $"the run of seed {run.Seed}")}.");
            }

            foreach (string anchor in run.Rolled)
            {
                rolled[IndexOf(scenario, anchor)]++;
            }

            foreach (string anchor in run.Fired)
            {
                fired[IndexOf(scenario, anchor)]++;
            }

            (run.EndedBy is { } endedBy ? Tallied(endings, endedBy) : stopped).Saw(seed);
            (run.Verdict is { } verdict ? Tallied(verdicts, verdict) : undecided).Saw(seed);

            foreach (var place in captures)
            {
                if (run.CapturedPlaces.Contains(place.Id))
                {
                    place.Saw(seed);
                }
            }

            foreach (var incident in incidents)
            {
                if (run.Incidents.Contains(incident.Id))
                {
                    incident.Saw(seed);
                }
            }

            foreach (var army in brokenArmies)
            {
                if (run.BrokenArmies.Contains(army.Id))
                {
                    army.Saw(seed);
                }

                if (run.RemovedArmies.Contains(army.Id))
                {
                    army.Removed++;
                }
            }

            foreach (var faction in sides)
            {
                var stood = run.Factions.First(f => string.Equals(f.Faction, faction.Id, StringComparison.Ordinal));
                faction.Saw(stood, seed);
                sidesTallied |= stood.DispositionMoved;
            }
        }

        return new BatchReport(
            scenario.Name,
            seeds,
            [.. scenario.Anchors.Select((a, i) => new AnchorTally(a.Id, a.Name, rolled[i], fired[i]))],
            [.. endings.Select(e => new EndingTally(e.Id, e.Runs, e.FirstSeed))])
        {
            Stopped = stopped.FirstSeed is { } firstStopped ? new StoppedTally(stopped.Runs, firstStopped) : null,
            Verdicts = scenario.Verdicts.Count > 0
                ? [.. verdicts.Select(t => new VerdictTally(t.Id, SideOf(scenario, t.Id), t.Runs, t.FirstSeed)), new VerdictTally(null, null, undecided.Runs, undecided.FirstSeed)]
                : [],
            Captures = [.. captures.Select(t => new PlaceCaptureTally(t.Id, t.Name, t.Runs, t.FirstSeed))],
            BrokenArmies = [.. brokenArmies.Select(t => new BrokenArmyTally(t.Id, t.Name, t.Runs, t.FirstSeed) { Removed = t.Removed })],
            Sides = sidesTallied
                ? [.. sides.Select(t => new FactionSideTally(t.Id, t.Name, [.. t.OnSides], t.Neutral, t.ChangedSide, t.FirstSeed, t.LeaderSucceeded))]
                : [],
            DeclaredSides = sidesTallied ? scenario.Sides.Declared : [],
            Incidents = [.. incidents.Select(t => new IncidentTally(t.Id, t.Name, t.Runs, t.FirstSeed))],
        };
    }

    /// <summary>The tally of <paramref name="id"/>, which joins <paramref name="tallies"/> last if this is the first run to meet it.</summary>
    private static Tally Tallied(List<Tally> tallies, string id)
    {
        var tally = tallies.Find(t => string.Equals(t.Id, id, StringComparison.Ordinal));
        if (tally is null)
        {
            tally = new Tally(id);
            tallies.Add(tally);
        }

        return tally;
    }

    /// <summary>The side the verdict with the id <paramref name="verdict"/> decides for: a verdict condition's, or the winner of the ending that gave it.</summary>
    private static Side? SideOf(Scenario scenario, string verdict) =>
        scenario.Verdicts.FirstOrDefault(v => string.Equals(v.Id, verdict, StringComparison.Ordinal))?.Side ?? scenario.EndingRule.WinnerOf(verdict);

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

    /// <summary>The runs, so far, that ended one way, saw something happen to one place or army, or saw one incident happen.</summary>
    /// <param name="name">The place's, army's or incident's name; an ending has none.</param>
    private sealed class Tally(string id, string name = "")
    {
        public string Id { get; } = id;

        public string Name { get; } = name;

        public int Runs { get; private set; }

        public ulong? FirstSeed { get; private set; }

        /// <summary>For an army, the runs, so far, in which an anchor removed it.</summary>
        public int Removed { get; set; }

        /// <summary>Counts the run of <paramref name="seed"/>, which comes after every run counted so far.</summary>
        public void Saw(ulong seed)
        {
            Runs++;
            FirstSeed ??= seed;
        }
    }

    /// <summary>
    /// For one faction, the runs, so far, that ended with it on each of <paramref name="declared"/>, the scenario's sides,
    /// or neutral, that saw it change side, and that saw its leader succeeded.
    /// </summary>
    private sealed class SideCount(string id, string name, IReadOnlyList<Side> declared)
    {
        private readonly int[] _onSide = new int[declared.Count];

        public string Id { get; } = id;

        public string Name { get; } = name;

        /// <summary>The runs that ended with the faction on each declared side, in declaration order.</summary>
        public IEnumerable<SideRuns> OnSides => declared.Select((side, i) => new SideRuns(side.Id, _onSide[i]));

        public int Neutral { get; private set; }

        public int ChangedSide { get; private set; }

        /// <summary>The first seed whose run saw the faction change side.</summary>
        public ulong? FirstSeed { get; private set; }

        public int LeaderSucceeded { get; private set; }

        /// <summary>Counts the run of <paramref name="seed"/>, which comes after every run counted so far, and where the faction <paramref name="stood"/> in it.</summary>
        public void Saw(BatchedFaction stood, ulong seed)
        {
            if (string.Equals(stood.Side, Side.NeutralId, StringComparison.Ordinal))
            {
                Neutral++;
            }
            else
            {
                _onSide[IndexOf(stood.Side)]++;
            }

            if (stood.ChangedSide)
            {
                ChangedSide++;
                FirstSeed ??= seed;
            }

            if (stood.LeaderSucceeded)
            {
                LeaderSucceeded++;
            }
        }

        private int IndexOf(string side)
        {
            for (int i = 0; i < declared.Count; i++)
            {
                if (string.Equals(declared[i].Id, side, StringComparison.Ordinal))
                {
                    return i;
                }
            }

            throw new KeyNotFoundException($"The scenario declares no side '{side}'.");
        }
    }
}
