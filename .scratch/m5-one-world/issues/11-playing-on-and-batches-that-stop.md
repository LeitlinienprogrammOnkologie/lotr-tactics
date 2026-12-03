# 11: Playing on, and batches that stop at the verdict

**Part:** 5A

**What to build:** Batches stop at the verdict, and the viewer can play on after a verdict and after an ending (P7; spec, "Verdicts").

**Blocked by:** 10

**Status:** done

- [x] `batch` stops each run at its verdict unless asked for the aftermath. Its report gains a verdicts table when the scenario has verdicts, and is unchanged otherwise.
- [x] After its ending a run stays ended for the CLI. On request it can be simulated further, with no ending checked again and Fate closed. A run played on stays a pure function of its inputs.
- [x] The viewer shows the verdict as a turning point with a card, plays on, and offers to play on after the ending.
- [x] `npm test` covers the card and the offer, and the smoke check plays the Ember War past its verdict.
- [x] The slices' golden runs, target shares and speed checks, and the browser's golden-run check, pass unchanged.

**Done (agent), 3 December 2026:**

- **Data.** None new: a scenario needs nothing to be played on.
- **Types.**
  - `Run.PlayOn()` plays one day past the ending, `Run.DaysPlayedOn` counts them, and `Run.Complete(scenario, seed, fate, daysPlayedOn)` replays such a run. All three are in `Runs/Run.PlayingOn.cs`. `IsOver`, `EndedBy` and `SimulateTick` mean what they did. While a run is over, `Tick` is the last day it lived.
  - `Run.CompleteToVerdict(scenario, seed, fate)` stops at the verdict, or at the ending if none comes first.
  - The snapshot has `daysPlayedOn`, left out while it's 0.
  - `BatchedRun.EndedBy` is null for a run stopped at its verdict, and `BatchedRun.Verdict` is the verdict's id. `BatchReport.Stopped` and `BatchReport.Verdicts` (`VerdictTally`) are the new tallies.
- **Errors.** `The run has not ended by tick 12, so it cannot be played on past its ending.` A batch refuses a run taken past its verdict but not to its ending, and one played on: `A batch tallies runs as they stood when they got their verdict or ended, but that of seed 1 was given on tick 20.`
- **Playing on: rules.**
  - A day played on is lived like any other. No ending is checked, so the run keeps the one it had, and Fate is closed: her locked placements shift nothing, her pending inputs are too late, and placing or withdrawing is refused as after any ending.
  - Verdict conditions are still checked, so a war that ended undecided can be decided while it's played on. The ticket switches off endings and Fate only.
  - The run is a pure function of (scenario, seed, fate inputs, days played on). ADR-0004 has an amendment for it.
- **Batches: rules.**
  - `batch` stops at the verdict, and `--aftermath` plays each run to its ending. `--processes` works with both.
  - The Ending table gains a last row, `stopped at its verdict`, only if a run was. After it comes `Verdict | Runs | First seed | Side`: the conditions in scenario order, then the ending rule's as met, then `none`. Without verdict conditions the report is as it was.
  - A verdict from the ending rule comes with the ending, so such a run counts as ended. Every other tally of a stopped run counts up to its verdict's day.
- **The viewer.**
  - The verdict is a turning point. Its entry moves out of the day's card into one of its own. The ending rule's verdict has no entry, so it has no card, and the summary's sentence tells it.
  - The summary and the transport offer **Play on**. Space and → do nothing at the ending until it's been taken. After that they play and step as before, and the status line says how the run ended and on which day.
  - The worker's lookahead passes the ending only once the run has been played on. The logic is in `watch/ending.ts`, pure and tested.
- **Expected files changed:** none.
- **Wheel of Time check.** It survives: playing on and the batch know only an ending, a verdict and a number of days, so the Last Battle's aftermath plays on as any other does.
- **Tests.** `Runs/PlayingOnTests` (6), `Snapshots/PlayingOnSnapshotTests` (2), `Batches/BatchVerdictTests` (6), 1 more in `Batches/BatchReportTests`, `Cli/BatchAftermathTests` (5), the usage line in `Cli/BatchProcessesTests`, `ending.test.ts` (6) and 2 more in `pacing.test.ts`. The smoke check gained the verdict's card, the summary's sentence and four days past the ending.
- **Not covered by the smoke check:** that Fate's buttons are off while a run is played on. Every anchor of the Ember War has rolled by seed 1's ending, so there's no button left to look at. The core's tests show Fate is closed, and the page disables the buttons of any run that is over, as before.
- **Docs.** design.md §10, §11 and §12, ADR-0003 (one sentence), ADR-0004 (amendment), GLOSSARY.md (Playing on) and web/README.md.
- **Merge.** Merged `m5-one-world` four times as it moved: with tickets 09 and 22, 14, 15 and 18. The one conflict was two neighbouring doc comments in `web/src/core/core.ts`, and both stay. I changed no golden run or fixture, so there was none to regenerate.
- **Checks**, on the merged tree. Release build with 0 warnings. `dotnet test`: 2,236 passed, none skipped or failed, the target shares and speed checks among them. `baseline/compare-slices.sh` with 100 seeds and batches of 1,000: 900 runs and 9 batches, none differ. In `web/`, run before the merge of 18, which changed nothing in `src/` or `web/`: typecheck clean, `npm test` 55 passed, `npm run golden` 10 of 10, and `npm run smoke` 47 checks ok.
  - `batch --runs 1000` on the Ember War: 694 runs decided by `horde-broken`, 61 by `crown-wins`, 245 not at all. `--aftermath` gives the same verdicts, and the 50.4% of `crown-wins` endings that tickets 14 and 18 quote.
- **The smoke check's frame gap is close to its limit, and I can't say whether this ticket adds to it.** Rohan and the Ents had the longest gap in every run, as it has since milestone 3 (50 to 67 ms then, cause never traced). A game was running, with the CPU at 87% when I looked.
  - With this ticket, 8 runs since the first merge gave 50, 100, 67, 67, 83, 83, 100 and 50 ms. The first 100 **failed** the check and the second just passed. The failed one passed when run again alone.
  - `m5-one-world` without it (9dcb9da), 5 runs: 50, 50, 67, 67 and 100 ms, the last of which failed too.
  - Six of those runs alternated the two builds: 67, 67 and 100 ms without, 83, 83 and 100 with. That's one frame more in two pairs out of three, which three pairs can't tell from chance. The limit is unchanged.
- **For later tickets:**
  - Any that quotes a batch's shares on a scenario with verdicts: an ending's share now leaves out the runs stopped at their verdict. Use `--aftermath` for endings of whole runs. In a test, `Batch.Complete(scenario, seeds)` stops at the verdict, and `Batch.Complete(scenario, seeds, seed => Run.Complete(scenario, seed))` doesn't.
  - 12: the frame gap above is worth a run on a quiet machine, with and without this ticket.
  - 16 and 17: `over` still disables Fate's panel while a run is played on, and the worker's inputs carry `day` where they had `tick`, which is the same number until the run ends. `momentOf` in `pacing.ts` gives no warning once it has.
  - 28: the days after an ending are paced and looked ahead like any other, so the whole world needs nothing more to be played on.
  - 29: `Run.CompleteToVerdict` is what the whole world's speed check times, and what `batch` plays.
