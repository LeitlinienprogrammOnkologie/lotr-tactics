# 15: What taking points back costs

**Part:** 5B

**What to build:** A withdrawal returns everything on the day the points were placed, and half afterwards (spec, "Rules"; design §3).

**Blocked by:** 14

**Status:** done

- [x] Points placed that day come back in full. Of the rest the withdrawal takes back, half comes back, rounded down over all of them together, so a single point is lost and two return one.
- [x] The account says what was lost, and the CLI's closing account shows it.
- [x] Points on a hinge that never rolls stay locked, as now.
- [x] With the percentage price, a withdrawal refunds in full as before.
- [x] The slices' golden runs, target shares and speed checks, and the browser's golden-run check, pass unchanged.

**Done (agent), 3 December 2026:**

- **The rule** is `FatePrice.LostByWithdrawing(standing, tick)` (`Placements/FatePrice.cs`): how many points of each placement standing on an anchor are lost if they're withdrawn together on that tick. With the percentage price it's none. With the odds price it's none of those placed that day, and of the others together half, rounded up. `FateAccount.MakeNext` is the one place that calls it, live, in a replay and in the start's check alike.
- **The account.** `PlacementRecord.Lost` is a placement's part of what its withdrawal lost, and `FateAccount.Lost` is their sum. `Refunded` is now what came back, and `Free` is less what was lost. A withdrawn placement stays `Refunded`, even a single point that's lost whole. The half is of all the older placements together, so which of them an odd point is lost from is only bookkeeping: it's the first. Of +1 and +1, the first is lost and the second comes back.
- **The closing account** has a "lost" part with the odds price only, 0 included: `Fate points: budget 12, spent 0, refunded 3, lost 2, locked 0, unused 10.` A placement's line says it where there is any: `the-smoke-at-scorchgate:-3@0 refunded 1 and lost 2 on 4 Sowing 412 (tick 3).` With the percentage price every line is as it was.
- **The snapshot** has `lost` on `fate` and on a placement, left out of the JSON while it's 0, as ticket 10 did with `verdict`. So the tick-1 snapshot golden didn't change by a byte. In `web/src/core/types.ts` both are optional.
- **Refusals** need no new words. Two new cases come of it, both refused through the check each input already passes:
  - A placement that counts on points a withdrawal lost: `costs 3 fate points, but only 2 of the fate budget of 4 are free then.`
  - A live withdrawal that would leave too little for a placement given for a later tick. `Run.Withdraw`'s doc says so.
  - The start's check counts a placement made too late as standing, as before. So if one is withdrawn later, it counts as losing points there, though the run itself loses none.
- **The half isn't scenario data.** ADR-0010 says every number is, but the data shape the spec settled has no field for it, and ticket 13 has every field needed. It's `OddsPrice`'s own, and design.md §3 says so. To be collected in "Decided during implementation" (19).
- **Expected files changed**: `the-ember-war.seed-1.placements.txt`, one line, which gains `lost 0`. Its inputs and `rolledAt` are the same.
- **Why the slices can't have moved.** The percentage price loses nothing, so every sum is as it was, and the new words are printed only where something was lost or the price is the odds.
- **Tests.**
  - `Runs/OddsPlacementTests`: what comes back and what's lost over nine withdrawals, lost points refused at the start and live with the same words, the live withdrawal refused, a withdrawal after the roll, points locked on a hinge that never rolls, and the snapshot. With `Lost` left out of `Free` for a moment, ten of them failed.
  - `Runs/PlacementTests` checks that percentage points never lose anything, in every test that reads the account.
  - `Runs/LiveFateReplayTests` compares `Lost` too, and its Fate now withdraws from where a placement stands, if there is one. Before, 60 runs of the road lost 60 points, and now 135. Helm's Deep runs last two to five days and lose 3.
  - `InventedWorld/EmberWarFateTests`: the closing account of a withdrawal that loses points and of one that doesn't.
- **Docs.** design.md §3, and the docs of `Withdrawal`, `Run.Start`, `Run.Withdraw` and `FateAccount`. ADR-0010 and the glossary already had the rule.
- **Wheel of Time check**: it survives. It's about Fate's points and the day they were placed, and names nothing of any world.
- **Merge.** `m5-one-world` hadn't moved since this branch left it, at ticket 14's merge.
- **Checks.** Release build with 0 warnings. `dotnet test`: 2,212 passed, none skipped or failed, the target shares and speed checks among them. `baseline/compare-slices.sh` with 100 seeds and batches of 1,000: 900 runs and 9 batches, none differ. In `web/`: typecheck clean, `npm test` 47 passed, `npm run golden` 10 of 10, and `npm run smoke` with every check ok.
- **For later tickets:**
  - 16: the usage says `--withdraw` refunds placements "if it has not rolled yet". With the odds price it has to say what comes back.
  - 16, 17: what a withdrawal would return now is the cost of what stands on the hinge, less the sum of `LostByWithdrawing` at the run's tick. Nothing in the snapshot says it yet. The browser shouldn't work it out again.
  - 17: `FatePanel.tsx` doesn't show `lost` yet. Its words for a placement say "refunded" for one that lost points, and the pips' title leaves the lost points out. The pips themselves count them as used.
  - Any that changes the Ember War regenerates its golden run with placements, as ticket 14 says, with the same command line.
