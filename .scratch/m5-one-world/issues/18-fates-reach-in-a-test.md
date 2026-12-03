# 18: Fate's reach in a test

**Part:** 5B

**What to build:** A test helper measures how far points move an arc's main outcome, and the Ember War plays with the new price (spec, "Reach", "Rules").

**Blocked by:** 14

**Status:** done

- [x] The helper takes a scenario, an outcome and a list of placements, and gives the shift on both seed ranges.
- [x] The Ember War uses the odds price. Its six anchors are certain, so none is a hinge, and it gains a hinge of its own. Its golden run is regenerated and reviewed.
- [x] A test shows a point for and a point against moving its outcome, early and late.
- [x] The Done section answers the Wheel of Time check in a line or two (ADR-0008, amended).
- [x] The slices' golden runs, target shares and speed checks, and the browser's golden-run check, pass unchanged.

**Done (agent), 3 December 2026:**

- **The helper** is `FateReach` (`tests/LotrTactics.Tests/Runs/FateReach.cs`). `new FateReach(scenario, outcome, settled)` takes the outcome as a predicate on a run. `With(placements)` gives one `OutcomeShift(Seeds, Without, With)` for seeds 1 to 1,000 and one for 1,001 to 2,000, and `Shift` is the share with the placements less the share without, so 0.1 is ten percentage points more often.
  - Both plays of a seed draw alike, since an anchor's draw is its own. So a shift strays less than two unrelated batches would differ.
  - The runs without placements are played once and shared by every plan measured with the same `FateReach`.
  - `settled` is optional: asked after each day, it says that the rest of the run can't change the outcome, and the run is played no further. Without it, each run is played to its end.
  - The placements are given at the start of each run and paid from the scenario's own budget. A plan the scenario doesn't allow throws the core's `FateException`.
- **The second box was done in ticket 14**, which has the hinge, the price and both golden runs. I generated both golden runs again, and neither differs. The Ember War now has nine anchors, and the eight that aren't the hinge are certain.
- **The Ember War's reach** (`InventedWorld/EmberWarFateTests`): how often the Crown wins within the first twenty days, with one point on the smoke at Scorchgate.

  | Point | Seeds 1 to 1,000 | Seeds 1,001 to 2,000 |
  | --- | --- | --- |
  | None | 44.2% | 44.1% |
  | For, early (tick 0) | 26.9% (−17.3) | 25.3% (−18.8) |
  | For, late (tick 7) | 32.5% (−11.7) | 32.2% (−11.9) |
  | Against, late (tick 7) | 56.8% (+12.6) | 56.9% (+12.8) |
  | Against, early (tick 0) | 63.5% (+19.3) | 63.4% (+19.3) |

  - The test's ranges for early and late points meet at 15 percentage points and don't overlap. With an early factor of 1, the test fails.
  - The twenty days are there for the cost. Runs the Crown doesn't win go on to tick 35 to 59, and playing 10,000 runs to their end took twice as long.
  - Over whole runs, as ticket 14 measured them, I checked both ranges with `batch --place`. The Crown wins 50.4% and 52.8% without Fate. With one early point it's 35.5% and 38.1% for, and 67.3% and 69.7% against. With one late point it's 40.4% and 43.4% for, and 61.6% and 63.8% against.
  - Three early points move that by 28 to 31 percentage points. That's more than an arc's target of 10 to 20, since the whole war turns on one hinge. The target is the War of the Ring's, and the Ember War isn't tuned to it.
- **Tests.** `Runs/FateReachTests` measures a scenario whose only hinge is an even chance, where one point makes it two in three or one in three, and checks the sharing and the early stop.
- **Docs.** design.md §15 names the helper.
- **Wheel of Time check**: it survives. The outcome is any predicate on a run and the plan any placements, so it can ask how often a Forsaken is unmasked as well as who wins. The number of sides, the calendar and the length of the war don't matter to it.
- **Why nothing else can have moved.** Only tests and a line of design.md changed.
- **Merge.** Merged `m5-one-world` with ticket 15. The one conflict was two tests added at the same place in `EmberWarFateTests`, and both stay. Its golden run with placements is ticket 15's own, and generating it again changed nothing.
- **Checks**, on the merged tree. Release build with 0 warnings. `dotnet test`: 2,216 passed, none skipped or failed, the target shares and speed checks among them. `baseline/compare-slices.sh` with 100 seeds and batches of 1,000: 900 runs and 9 batches, none differ. In `web/`: `npm run golden` 10 of 10, typecheck clean, `npm test` 47 passed. I didn't run the smoke check, since it covers nothing this ticket changed.
- **For later tickets:**
  - Any that changes the Ember War may move the shares above. Its reach test plays 10,000 runs of up to twenty days, which took 21 to 36 seconds on a machine at 73 to 96% load. It's among the suite's longest tests, and the whole suite took 48 seconds.
  - 29: keep one static `FateReach` for "Frodo reaches Rivendell", and give it a `settled`, such as his arrival, his loss or a date after which it no longer counts. Otherwise all 2,000 runs of each plan play the whole war and its aftermath. `Without` is the share the 60 to 75% target is about, so that check needs no runs of its own. Two plans, one for and one against, come to 6,000 runs, one after another in one process.
