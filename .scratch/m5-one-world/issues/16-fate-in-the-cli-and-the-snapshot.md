# 16: Fate in the CLI and the snapshot

**Part:** 5B

**What to build:** The CLI places points, and the snapshot says what the panel needs (spec, "CLI, snapshot and viewer").

**Blocked by:** 15

**Status:** done

- [x] `--place hinge:+2@5` means two points with the odds price and percentage points on the slices. The usage and the refusals say which.
- [x] The snapshot's anchors gain the hinge flag, source, arc and what they follow, and for a hinge its chance now and once the early bonus counts.
- [x] Existing snapshot goldens only gain fields.
- [x] The browser's exports carry them, and Fate's live inputs work with both prices.
- [x] The slices' golden runs, target shares and speed checks, and the browser's golden-run check, pass unchanged.

**Done (agent), 3 December 2026:**

- **An anchor's snapshot** (`AnchorSnapshot`, and `AnchorSnapshot` in `web/src/core/types.ts`) gains:
  - `hinge`, `source`, `arc` and `follows`, as the scenario has them.
  - `earlyProbability`: for a hinge yet to roll with the odds price, its chance once the early bonus counts for **every point that stands there now**. It's the same as `probability` if it counts already or nothing stands there. There's none for any other anchor, with percentage points, or once the hinge has rolled. `probability` is still the chance now.
  - `withdrawal: { returns, loses }`: what withdrawing on the run's tick would do, with either price. It's left out while nothing stands there, so `returns: 0` means that the points would all be lost. The names differ from the account's `refunded` and `lost`, which say what has happened.
- **Which price applies** is `fate.odds: { perPoint, limit, earlyDays, earlyFactor }`, the scenario's `OddsPrice`. With percentage points there's no `odds`.
- **The JSON leaves out what isn't so or isn't there**, as tickets 10 and 15 did for `verdict` and `lost`. So the slices' snapshots gain only `withdrawal`, and only where a placement stands.
- **Where it's worked out**: `FatePrice.EarlyProbabilityOf` beside `ProbabilityOf`, both through one sum of strengths (`OddsPrice.Moved`), and `FateAccount.WithdrawalFrom`, through the same `LostByWithdrawing` a withdrawal uses. The browser works out nothing.
- **The CLI.** `--place hinge:+2@5` needed no new parsing: the options are read before the scenario, so the shift is only a number there, and the core says what it means. The usage now says what a shift is with `"costPer10Points"` and with `"odds"`, and what a withdrawal returns with each. A malformed `--place` is told both, since no scenario is loaded yet. The core's refusals already name the unit (`+200 percentage points`, `+30 points`), and a test now pins them for `run` and `batch`.
- **The browser.** No new export: `RunExports.Snapshot` carries it all, and `Place` takes a number for either price. `golden-runs.json` may now give part of a run's snapshot (`snapshot: { tick, anchors, fate }`). The Ember War's run with placements gives the smoke, an anchor that follows another, and Fate on tick 4. `EmberWarFateTests` and `web/scripts/golden.ts` both compare it, the second with Fate's inputs made live through the exports and also in the folder form, where `arc` is checked. I changed a digit of `earlyProbability` and the name in `follows` there for a moment, and the browser's check failed. The slices' runs with placements show live inputs with percentage points.
- **The Ember War** has three anchors that say what they follow: `word-of-the-bargain` and `the-margrave-yields` follow `the-margraves-bargain`, and `the-lamp-goes-out` follows `quillmere-rises`. Nothing in a run reads it, and neither golden run changed.
- **Expected files changed**: `helms-deep.seed-1.tick-1.snapshot.json` gains `"withdrawal": { "returns": 5, "loses": 0 }` at the Huorns, and nothing else.
- **Why the slices can't have moved.** A run reads none of this. `OddsPrice.ProbabilityOf` was split in two with the same sums in the same order, and the percentage price's wasn't touched.
- **Tests.** `Snapshots/HingeSnapshotTests` (the fields, both chances as the points grow old, what a withdrawal would do beside what it then did, the price, the JSON), `EmberWarFateTests` and `Cli/FateOptionTests`.
- **Docs.** `web/README.md` (the golden check), and the docs of `AnchorSnapshot`, `FateSnapshot`, `FateOptions` and `RunExports.Place`. design.md §3 and §11 already said all of it.
- **Wheel of Time check**: it survives. A source, an arc and what an anchor follows are the scenario's own words and ids, and every number of the price comes from its data.
- **Merge.** Merged `m5-one-world` with tickets 18, 11 and 23, without conflicts.
- **Checks**, on the merged tree. Release build with 0 warnings. `dotnet test`: 2,255 passed, none skipped or failed, the target shares and speed checks among them. `baseline/compare-slices.sh` with 100 seeds and batches of 1,000: 900 runs and 9 batches, none differ. In `web/`: typecheck clean, `npm test` 55 passed, `npm run golden` 10 of 10, and `npm run smoke` with every check ok.
- **For later tickets:**
  - 17: choose the panel by `snapshot.fate.odds`. Group by `arc` (absent is the one group with no arc), and fold by `follows` up to its root, which need not be a hinge. In the Ember War two roots that aren't hinges have followers, and the hinge has none.
  - 17: `limit`, the standing placements' `shift`s and `fate.free` say which of −1 and +1 the core would take. It refuses the others with the reason.
  - 17: the day the bonus counts for a placement is its `tick` plus `earlyDays`.
  - 17: **"near ones first" has nothing in the snapshot beyond what was there.** The worker's lookahead says what rolls in the next two days, and the scenario's order is the story's within an arc. Only some anchors have a date window, and most of the Road's wait for someone to be somewhere, so I didn't add one. If the panel needs it, it would be the ticks between which an anchor's own date windows let it roll, worked out in the core, since the viewer can't count on a scenario's calendar.
  - 17: the panel doesn't show `lost` yet, as ticket 15 said.
  - Any that changes the Ember War's first five days may change the `snapshot` in `golden-runs.json` as well. `EmberWarFateTests` prints what it is now.
