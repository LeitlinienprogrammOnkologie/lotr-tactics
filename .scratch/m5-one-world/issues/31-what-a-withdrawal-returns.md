# 31: What a withdrawal returns

**Part:** 5B

**What to build:** The share of a hinge's points that a withdrawal returns after the day they were placed is scenario data, as ADR-0010 has every number of Fate's, and not a half written into the engine (spec, the open question on the half that a withdrawal returns, whose proposal the user accepted on 4 December 2026; design §3).

**Blocked by:** None, can start immediately

**Status:** done

- [x] `fate.odds` needs `"withdrawal": { "returns": 0.5 }`: the share, from 0 to 1, that comes back of the points placed on an earlier day, rounded down over all of them together. The loader checks it, and its errors name the field.
- [x] `OddsPrice` uses it, and points placed that day still come back in full.
- [x] The snapshot's `fate.odds` carries it, and the panel's line on the price and the CLI's usage read it instead of repeating the half.
- [x] The Ember War gains the line, and its golden runs don't change.
- [x] Design §3 says so, and the spec's open question becomes a decided entry. ADR-0010 stays as it is, since it already says the number is data.
- [x] The slices have no such rule, and their golden runs, target shares and speed checks, and the browser's golden-run check, pass unchanged.

**Done (agent), 4 December 2026:**

- **The data.** `"withdrawal": { "returns": 0.5 }` inside `fate.odds`, needed as `early` is (`ScenarioFile.Fate.cs`, which documents it). `returns` is a `decimal`, as the budget is, so a share such as 0.57 of 100 points returns 57 and not 56.99999999999999 rounded down. 0 and 1 are allowed: all of the older points lost, or none. The errors:
  - `fate.odds.withdrawal.returns must be a share from 0 to 1, but is -0.1.`
  - Left out, the reader's own words, as for `early`: `... missing required properties including: 'withdrawal'.`, and `'returns'` inside it.
- **The rule.** `OddsPrice(PerPoint, Limit, EarlyDays, EarlyFactor, WithdrawalReturns)`, the last one needed. `LostByWithdrawing` loses, of the points placed before the withdrawal's tick, all taken together, what `WithdrawalReturns` of them, rounded down, leaves. Points placed that tick still lose nothing. Each placement in order loses what it adds to the loss of those before it, so with a half an odd point is still put down to the first, as ticket 15 had it.
- **The snapshot.** `OddsSnapshot` gains `WithdrawalReturns`, `withdrawalReturns` in its JSON, and `web/src/core/types.ts` with it.
- **The words.**
  - The panel's line on the price (`priceText` in `web/src/watch/fate.ts`) reads the share. A half reads as before, "half of them are lost, rounded up". Another share reads as the percentage lost, such as "25% of them are lost, rounded up". None returned reads "all of them are lost", and all returned "Taken back, they all come back."
  - The CLI's usage can't know the scenario, so it names the field: "and of the rest the share that the scenario's "fate.odds.withdrawal.returns" gives, rounded down."
- **The Ember War** returns 0.5. With a half, what's lost of n older points is n less n/2 rounded down, which is n/2 rounded up, the very sum ticket 15 worked out, so no run can have moved. Both its golden files were regenerated with the CLI and are the same to the byte. `golden-runs.json`'s pinned snapshot gains `"withdrawalReturns": 0.5` in `fate.odds`, as both checks compare `fate` whole.
- **Why the slices can't have moved**: the percentage price wasn't touched, and the slices' JSON has no `odds`, so the tick-1 snapshot golden didn't change.
- **Tests.**
  - `Scenarios/FateDataTests`: the share is read from the data (0.25), any share from 0 to 1 loads, and four errors: below 0, above 1, no `returns`, no `withdrawal`. The rows that test other fields give a withdrawal, so their own error stays the first one found.
  - `Runs/OddsPlacementTests`: ten withdrawals at shares of 0, 1, three quarters and a quarter, with points placed that day among them, and the share taken exactly (0.57 of 100). Eight of the ten and the exact one failed before `OddsPrice` read the share.
  - `Snapshots/HingeSnapshotTests`: the snapshot carries the scenario's share, also a quarter, and its JSON.
  - `Cli/FateOptionTests`: the usage's words. `web/src/watch/fate.test.ts`: the panel's words at 0.75, 0.7, 0 and 1.
  - Every odds price in the tests gained the line: `EmberWarFateTests`, `HingeTests`, `LiveFateReplayTests`, `FateReachTests`, `ScenarioFolderTests`, and `web/src/watch/pacing.test.ts`.
- **Docs.** Design §3 (the share is data, half to start with, as in the Ember War) and §16's row, the docs of `OddsPrice`, `Withdrawal`, `OddsSnapshot` and the data format. The spec's open question is now a decided entry in 5B's rules, in place of the line that said the half isn't data. ADR-0010 and the glossary already had it right.
- **Wheel of Time check**: it survives. It's about Fate's points and the day they were placed, and names nothing of any world.
- **Merge.** `m5-one-world` moved to ticket 24's merge while this was built, and merged without a conflict. Ticket 24's tests read `places.md`'s places, routes and journeys, which tickets 20 to 23's commit on this branch didn't touch: it renamed only "Questions for you" to "What the review decided".
- **Checks**, after the merge: Release build with 0 warnings. `dotnet test`: 2,359 passed, none skipped or failed (2,321 before the merge), the 38 `WarOfTheRing*` tests among them, and `BatchSpeedTests` alone, 3 passed. `baseline/compare-slices.sh` with 100 seeds and batches of 1,000: 900 runs and 9 batches, none differ. In `web/`: typecheck clean, `npm test` 74 passed, `npm run golden` 10 of 10, and `npm run smoke` with every check ok.
- **For later tickets:**
  - 27: the War of the Ring's `fate.odds` needs `"withdrawal": { "returns": 0.5 }`, or it won't load.
  - 29: the share can be tuned with the early bonus. At 1 a withdrawal costs nothing, and the panel says so.
