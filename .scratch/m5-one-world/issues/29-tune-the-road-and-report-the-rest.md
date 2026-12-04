# 29: Tune the Road, and report the rest

**Part:** 5C

**What to build:** The Road's arc meets its targets in the whole world, and the rest is reported, not tuned (P12; spec, "Verdicts and tuning").

**Blocked by:** 18, 27, 32

**Status:** done

- [x] Without Fate, Frodo reaches Rivendell in 60–75% of runs on both seed ranges.
- [x] 3 points spent well move that by 10 to 20 percentage points, for and against, on both seed ranges.
- [x] 1,000 runs to the verdict meet the whole world's speed check, as a multiple of the reference batch.
- [x] A golden run pins seed 1, and the user has read its chronicle.
- [x] `docs/war-of-the-ring-tuning.md` records what was tried, how the war is decided without the missing arcs, and where runs wander or stall.

**Done (agent), 4 December 2026**, all but the user's reading of the golden chronicle, which came after (see the end):

- **The Road, tuned** (`docs/war-of-the-ring-tuning.md` has the trials, every 3-point plan and why). Three chances changed in `anchors/the-road-to-rivendell.json`, and nothing else in the data: `gildors-elves` 75% → 85%, `strider-joins-at-bree` 85% → 95% and `glorfindel-clears-the-bridge` 95% → 75%.
  - Without Fate, Frodo reaches Rivendell with the Ring in 65.3% of seeds 1 to 1,000 and 65.3% of seeds 1,001 to 2,000 (62.6% and 62.9% before).
  - Three points against `weathertop` bring him there 13.9 and 13.6 points more often, and three against `gildors-elves` 17.0 and 17.5 points less often. Before, three against Strider took 24 to 26 points and three against Gildor 20 to 21.
  - Why those three: a hinge at 85% falls to 41% with three against and rises to 98% with three for, so the Road's two likely hinges with costly misses made Fate far stronger against Frodo than for him. Strider at 95% falls only to 70%. Gildor at 85% and the Bridge cleared at 75% put back the arrival that Strider's change added, and make Weathertop's attack costlier, which is what three points for Frodo can avoid.
  - Effects that were tried and dropped, since they changed what the review accepted and didn't help against: the raid placing no Riders at Bree, and only the Witch-king hunting from the held Bridge.
- **The review document changed to match**, and says so: docs/war-of-the-ring/anchors.md has the three chances in the Road's "At a glance" with a note under the arc's heading, a 95% row in the hinges' price table, the Road's six hinges measured again in the tuned war (the outcome where each fired or missed, and what three points on it alone do), and a line in "What later tickets must know". `WarOfTheRingAnchorTests` reads the tables and failed until it did.
- **Tests** (`T/WarOfTheRing/`):
  - `WarOfTheRingRoadTests` (3), with one static `FateReach` whose run is settled once `the-nine-go-home` has fired, once the war has its verdict or on 25 December 3018, when the Fellowship set out (no run arrives after 16 November): without Fate 60% to 75% on both ranges, three against `weathertop` +10 to +20, three against `gildors-elves` −10 to −20. They take about 11 s together. At ticket 27's values the third fails, at −20.5 and −21.2, and the other two pass.
  - `WarOfTheRingSpeedTests`: 1,000 War runs, each played to its verdict by `Run.CompleteToVerdict` as `batch` plays them, take at most 50 times the reference batch, `WorldSpeedTests.MostTimesTheReference`, which is now `internal` and unchanged. `TimedRuns` has the turns both checks use (`InTurns`) and a settling with any play (`LetThemSettle`), and `WorldSpeedTests` uses them, with the same turns and seeds as before.
  - `WarOfTheRingGoldenRunTests` (2): the CLI prints `GoldenRuns/war-of-the-ring.seed-1.txt`, and `Run.Complete` gives its chronicle.
- **The golden run of seed 1** is `tests/LotrTactics.Tests/GoldenRuns/war-of-the-ring.seed-1.txt`, written by `lotr-tactics run data/scenarios/war-of-the-ring/scenario.json --seed 1` and played on to the war's ending. Its chronicle is the same before and after the tuning. golden-runs.json lists it, so:
  - `GoldenRun` knows a scenario of the repository's data: one with no fixture folder is `data/scenarios/<name>/scenario.json` (`IsFixture`, `ScenarioPath`).
  - `MainFactionTests`' golden-run theory takes only the fixtures' runs, since it rewrites a one-file scenario's factions and characters, which the War keeps in files of their own.
  - `web/scripts/golden.ts` plays a run whose scenario has no fixture from the repository's `data/`, as the .NET tests do, and nothing else in `web/` changed. The browser's check plays the War's seed 1 to its ending in WebAssembly, 477 ticks, byte for byte.
- **The rest of the war, reported, not tuned** (the tuning doc). With no anchor to destroy the Ring, the Shadow wins in 990 and 986 of 1,000: by the Nine bringing the Ring from the Road to Barad-dûr between 19 November and 13 December 3018 (about 35%), or by Frodo, whose will runs out in Rivendell about 1 June 3019, bringing it there between 22 June and 9 August (about 64%). The 10 and 14 others end undecided with someone else holding the Ring, most often Aragorn, whom no anchor sends to Mordor. Runs stall in Rivendell from October to June, in December to February and in March to May, and 81% of a run's days are quiet. The Hornburg falls, with no one to relieve it, in nearly every run that reaches March.
- **Ticket 27's two oddities**, reported with their causes, not fixed, since neither is a data or template fix alone:
  - Names with "The" capitalised mid-sentence ("Word comes from Aragorn of The Witch-king's riders"): templates put a name both first in a sentence and after other words, and the engine doesn't capitalise an entry's first letter. With that rule, the data could write "the". Places lack their article for the same reason ("making for Fords of Isen").
  - Hobbits passing the Ring for months (4 runs in 2,000 pass it three times or more; seed 300 eight times in 78 days): whoever claims it at will 0 turns to the Shadow, his companions take it from him and he takes it back, and only `frodo-turned` sends a claimer to Barad-dûr. The fix is content for "The Ring taken" arc, for review.
  - Also seen: a company keeps its name when its leader leaves ("Frodo set upon Frodo and his companions"); a Rider who takes the Ring after the Nine turned home stays at Minas Morgul, since `the-nine-go-home` gives no goal to reach Barad-dûr (seed 364; a reviewed effect of the rest of the war, so left); the Witch-king "turns against old friends" when his will runs out; and free hobbits fall on the Riders day after day, as ticket 23 saw.
- **Docs.** The tuning doc; anchors.md as above; design §15 names the War's speed check, the Road's reach test and the War's golden run.
- **Wheel of Time check:** nothing generic was built. `GoldenRun`, `TimedRuns` and the golden-run script name no setting, and work for any scenario in `data/scenarios/`.
- **Expected files changed:** none. No slice file and nothing of the Ember War changed.
- **Merge.** `m5-one-world` was still at 6f3a357, this branch's base, when I finished, so there was nothing to merge.
- **Checks:**
  - Release build with 0 warnings.
  - `dotnet test`: 2,434 passed, none skipped or failed (2,428 at the integration tip), the speed checks among them. Run alone, the War's speed check took 18.2 times the reference batch (20.1 the first time), and the generated world's 41.0 (42.1).
  - Web: `npm run golden` matches all 11 golden runs, the War's seed 1 among them. `npm run typecheck` is clean, and `npm test` passes 74 of 74.
  - `compare-slices.sh` with 100 seeds and batches of 1,000: 0 of 27 files differ from the baseline.

**The user read the chronicle**, 4 December 2026, and accepted it. They asked whether it has random events: it has no incidents, since incidents on the War's map are milestone 6's (spec, "Out of Scope"), and chance shows only in which anchors roll. In seed 1 every chance anchor that could roll on the Road came out the likely way, and in Rohan the two battles at the Fords and Saruman's march rolled.
