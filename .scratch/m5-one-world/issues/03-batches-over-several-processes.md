# 03: Batches over several processes

**Part:** 5A

**What to build:** `batch --processes <n>` shares the seeds out over several processes of the CLI (P3; ADR-0004, amended).

**Blocked by:** None, can start immediately

**Status:** done

- [x] The report is the same to the byte for 1, 2 and more processes, with and without Fate's placements. A test checks it.
- [x] A failing process fails the batch, with its error and the seeds it had.
- [x] The default is one process. The usage says so.
- [x] The core gains no threads, and the banned calls stay banned.
- [x] The slices' golden runs, target shares and speed checks, and the browser's golden-run check, pass unchanged.

**Done (agent), 3 December 2026:**

- **How it works.** There's no merging of tallies. `Batch` is split in two: `Batch.Play(seeds, play)` gives, for each finished run in seed order, a `BatchedRun` (plain data: what the report tallies of that run, and no more), and `Batch.Report(scenario, seeds, runs)` tallies them. `Batch.Complete` is one after the other, so one process and several go through the same tallying code, over the same runs in the same order. That's why the report can't differ: first seeds, the order of the ending rule's endings, percentages, and whether the sides are tallied at all come out of it as before. `Report` throws if it isn't given exactly the run of each next seed, so a short or mixed-up handover can't become a report.
- **Sharing out.** `SeedRange.InBlocks(n)`: ranges that follow one another, sizes at most one apart, the longer first, and no more blocks than seeds. The number is the user's, as `Environment.ProcessorCount` stays banned. There's no upper limit.
- **The processes** (`src/LotrTactics.Cli/BatchProcesses.cs`). Each is started with `batch`, the batch's own arguments as given, then `--runs` and `--first-seed` for its block (the last of a repeated option counts) and `--block-of <process id>`, an option that isn't in the usage. It writes each run as a line of JSON through a source-generated context. The executable is the one beside the CLI's assembly, or `dotnet lotr-tactics.dll` where there's none, so it works from the tests' bin folder, a published CLI, and a published CLI without its executable. I ran all three. With `--processes 1` no process is started.
- **Failing.** The batch prints nothing on standard output, and on standard error `The process with seeds 11 to 13 failed, with exit code 3:` (or `with seed 5`) followed by what that process wrote there. The batch's exit code is that process's. A run that throws is written out whole, with the new exit code 4 (`Program.BlockError`). In one process it's still unhandled, as before. A scenario that can't be loaded is reported by the batch itself, as with one process, before any other is started.
- **Which failure is reported.** The first in seed order, not the first in time, so the same error comes out each time. So a process that fails early is only reported once those with earlier seeds are done. Then the rest are stopped. I killed one of three by hand, the first and then the middle one: its seeds were named, and none was left running. If the batch's own process is killed, the others notice between two runs, through `--block-of`, and end (checked by hand: gone within a second). Without that they'd play on to the end, since .NET's console streams ignore a pipe nobody reads.
- **Tests.** `Cli/BatchProcessesTests`: the Ember War without placements, and Rohan and the Ents with placements and a withdrawal, over 23 seeds with 1, 2 and 3 processes, against no option at all; a placement the scenario can't take; a run that throws in the second block only (routes so long that their sum overflows a `decimal`); a scenario that can't be loaded; and the usage. `Batches/SeedRangeTests` covers the blocks, and `Cli/BatchCommandTests` the malformed values. They start 14 processes. With the machine free that's quick, but with a game running each took 2 to 4 s just to start, as `help` did.
- **Speed**, with a game running: 12,000 runs of Rohan and the Ents took 29.5 s in one process and 8.5 s in four, but 1,000 runs took longer in four (17.7 s against 11.3 s), since starting them was most of it. One process costs what it did: 1,000 runs of the Road took 5.1 to 5.8 s of CPU time, and the baseline CLI 5.5 to 5.7 s.
- **Docs.** design.md §12 (the CLI) and the usage. ADR-0004's amendment already said it. Its "threads inside the core" stay out: the core has none, and the CLI only waits for processes and reads their pipes.
- **Wheel of Time check.** Nothing here knows a setting. A much larger world only makes each run's line longer.
- **Expected files changed:** none.
- **Merge.** The `m5-one-world` tip had not moved from my base (89080f9), so there was nothing to merge.
- **Checks.** Build: 0 warnings. `dotnet test` in Release: 1,895 passed, none skipped or failed (the banned-call probe and the speed checks among them). `npm run golden`: all 7 match. `compare-slices.sh` with 100 seeds and batches of 1,000: 900 runs and 9 batches, none differ.
- **For later tickets:**
  - 11: the verdicts table needs the verdict as a field of `BatchedRun` (filled in `BatchedRun.Of`) and its tally in `Batch.Report`. Nothing needs merging, and the aftermath option reaches the other processes by itself, since they get the batch's arguments. `BatchedRun.Of` throws for a run that isn't over, so it must learn about a run stopped at its verdict.
  - 02: the whole world's speed check leaves `--processes` out (ADR-0004).
