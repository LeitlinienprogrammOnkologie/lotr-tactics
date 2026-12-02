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
        var endings = scenario.EndConditions.Select(c => new Tally(c.Id)).ToList();
        var brokenArmies = scenario.FieldedArmies.Select(a => new Tally(a.Id, a.Name)).ToList();
        // Only armies take places, so a scenario that fields none has no captures to tally, and reports as it always did.
        var captures = brokenArmies.Count > 0 ? scenario.Map.Places.Select(p => new Tally(p.Id, p.Name)).ToList() : [];
        var sides = scenario.Factions.Select(f => new SideCount(f.Id, f.Name, scenario.Sides.Declared)).ToList();
        // A scenario where no faction has a leader or moves has no sides worth tallying, and reports as it always did.
        bool sidesTallied = scenario.Factions.Any(f => f.Leader is not null);
        var incidents = scenario.Incidents.Incidents.Select(i => new Tally(i.Id, i.Name)).ToList();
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
                ending = new Tally(endedBy);
                endings.Add(ending);
            }

            ending.Saw(seed);

            foreach (var place in captures)
            {
                if (run.Captures.Any(c => string.Equals(c.Place, place.Id, StringComparison.Ordinal)))
                {
                    place.Saw(seed);
                }
            }

            foreach (var incident in incidents)
            {
                if (run.Incidents.Any(i => string.Equals(i.Incident, incident.Id, StringComparison.Ordinal)))
                {
                    incident.Saw(seed);
                }
            }

            foreach (var army in brokenArmies)
            {
                var broken = run.BrokenArmies.Where(b => string.Equals(b.Army, army.Id, StringComparison.Ordinal)).ToList();
                if (broken.Count > 0)
                {
                    army.Saw(seed);
                }

                if (broken.Exists(b => b.How == Broken.Removed))
                {
                    army.Removed++;
                }
            }

            foreach (var faction in sides)
            {
                faction.Saw(run, seed);
                sidesTallied |= run.DispositionMoved(faction.Id);
            }
        }

        return new BatchReport(
            scenario.Name,
            seeds,
            [.. scenario.Anchors.Select((a, i) => new AnchorTally(a.Id, a.Name, rolled[i], fired[i]))],
            [.. endings.Select(e => new EndingTally(e.Id, e.Runs, e.FirstSeed))])
        {
            Captures = [.. captures.Select(t => new PlaceCaptureTally(t.Id, t.Name, t.Runs, t.FirstSeed))],
            BrokenArmies = [.. brokenArmies.Select(t => new BrokenArmyTally(t.Id, t.Name, t.Runs, t.FirstSeed) { Removed = t.Removed })],
            Sides = sidesTallied
                ? [.. sides.Select(t => new FactionSideTally(t.Id, t.Name, [.. t.OnSides], t.Neutral, t.ChangedSide, t.FirstSeed, t.LeaderSucceeded))]
                : [],
            DeclaredSides = sidesTallied ? scenario.Sides.Declared : [],
            Incidents = [.. incidents.Select(t => new IncidentTally(t.Id, t.Name, t.Runs, t.FirstSeed))],
        };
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

        /// <summary>Counts the run of <paramref name="seed"/>, played after every run counted so far.</summary>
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

        /// <summary>Counts the finished run of <paramref name="seed"/>, played after every run counted so far.</summary>
        public void Saw(Run run, ulong seed)
        {
            var side = run.SideOfFaction(Id);
            if (side.IsNeutral)
            {
                Neutral++;
            }
            else
            {
                _onSide[IndexOf(side)]++;
            }

            if (run.SideChanges.Any(c => string.Equals(c.Faction, Id, StringComparison.Ordinal)))
            {
                ChangedSide++;
                FirstSeed ??= seed;
            }

            if (run.Successions.Any(s => string.Equals(s.Faction, Id, StringComparison.Ordinal)))
            {
                LeaderSucceeded++;
            }
        }

        private int IndexOf(Side side)
        {
            for (int i = 0; i < declared.Count; i++)
            {
                if (declared[i] == side)
                {
                    return i;
                }
            }

            throw new KeyNotFoundException($"The scenario declares no side '{side.Id}'.");
        }
    }
}
