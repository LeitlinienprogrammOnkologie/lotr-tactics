# 08: Batch runs and the speed check

**What to build:** A batch mode in the CLI that runs a scenario across a range of seeds and reports how often each anchor fired and how the runs ended. It's the tool for tuning anchor probabilities, goal weights and the fate budget (design §12).

**Blocked by:** 06

**Status:** done

- [x] The batch report lists each anchor's firing rate and the share of runs ending on each ending or end condition.
- [x] The same seed range always gives the same report. Any parallelism runs whole runs outside the core, and results are combined in seed order.
- [x] An exit-check test verifies that 1,000 runs finish in under a minute on the development machine (design §15). It uses the current scenario for now, and ticket 20 runs it again on the milestone scenario.

## Comments

**Done (agent):**

- Core, `LotrTactics.Core.Batches`: `Batch.Complete(scenario, seeds)` plays one run per seed, one after another in seed order, and returns a `BatchReport(Scenario, Seeds, Anchors, Endings)`, which is plain data. `SeedRange(First, Count)` needs at least one seed and may not pass `ulong.MaxValue`. `AnchorTally(Anchor, Name, Rolled, Fired)` covers every anchor in scenario order, including those that never rolled. `EndingTally(Ending, Runs, FirstSeed)` covers every end condition in scenario order, then any other `Run.EndedBy` value (ticket 17's endings) in the order the seeds first reach it. `FirstSeed` is the lowest seed that ended that way, so `run --seed` can replay it.
- An overload `Batch.Complete(scenario, seeds, play)` takes a `Func<ulong, Run>` for runs that need more than a scenario and a seed, such as fate placements (tickets 07 and 20). It throws if `play` gives a run that isn't over or has a different seed.
- `BatchReport.ToText()` prints a line naming the scenario and the seeds, then an anchor table (id, rolled, fired, name) and an ending table (id, runs, first seed). Each count is followed by its share of the runs, such as `853 (85.3%)`.
- CLI: `lotr-tactics batch <scenario.json> [--runs <n>] [--first-seed <n>]`. It defaults to 1,000 runs from seed 1 and uses the same exit codes as `run`. `Program` is now `partial`, and the command lives in `Program.Batch.cs`.
- No parallelism. 1,000 runs of the current scenario take about 0.1 s one after another, so nothing needs it.
- Speed check: `GoldenRuns/BatchSpeedTests` times `batch data/scenarios/road-to-rivendell.json --runs 1000` through `Program.Run`: loading, playing and writing the report. It fails at one minute and writes the measured time to the test output. Only its three-line `WallClockTime` helper suppresses RS0030 for `Stopwatch`, with a comment explaining why. Ticket 20 reruns it on the milestone scenario if that scenario stays at the same path.
- Seams under test: `Batch.Complete` on the test map (`BatchTests`), `SeedRange` (`SeedRangeTests`), `BatchReport.ToText` against a hand-written report (`BatchReportTests`), the `batch` command (`BatchCommandTests`), and the real scenario (`RoadToRivendellBatchTests`, `BatchSpeedTests`).
- Possible glossary gap: "batch" (many runs of one scenario across a range of seeds) is used in design §12 but isn't in `GLOSSARY.md`.
