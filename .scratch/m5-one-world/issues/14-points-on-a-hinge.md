# 14: Points on a hinge

**Part:** 5B

**What to build:** Placements move a hinge's odds, up to the limit, and early ones count for more (spec, "Rules"; ADR-0010).

**Blocked by:** 13

**Status:** done

- [x] A placement is a whole number of points, for or against. Placing on an anchor that isn't a hinge is refused with the reason, and so is going past the limit.
- [x] The limit counts points placed, before the bonus. Points for and against never stand on one hinge together (P9).
- [x] Each placement counts the early factor if it has stood for the early days when the hinge rolls. The odds are multiplied by `perPoint` to the power of the summed strengths.
- [x] Strength is worked out as one product in one place, so a weight of fate can join it.
- [x] Powers use the core's own exponentials and logarithms, and a test plays the same placements natively and in WebAssembly.
- [x] Worked examples pin ADR-0010's numbers: 2%, 50%, 80% and 99% with points for and against, early and late.
- [x] The slices' golden runs, target shares and speed checks, and the browser's golden-run check, pass unchanged.

**Done (agent), 3 December 2026:**

- **Where the rules are.** Each `FatePrice` now brings its own (`Placements/FatePrice.cs`): `Describe` (the words for a shift), `WhyNever` (what it never allows on an anchor), `WhyNotBeside` (what it doesn't allow beside the points standing) and `ProbabilityOf(anchor, standing, tick)`. `FateAccount` keeps what both prices share, and no longer asks which one it has. The percentage price's rules moved there as they were.
- **`Placement.Shift` stays** and means whole points with the odds price, so the inputs' shape, `golden-runs.json`, `RunExports` and the worker are unchanged. Its doc says both.
- **Strength** is `OddsPrice.StrengthOf`: points times the early factor if `tick - placement.Tick >= EarlyDays`. A weight of fate joins that product, and `ProbabilityOf` has the anchor at hand for it. The power is `Maths.Exp(strength * Maths.Log(PerPoint))`. With nothing standing, the hinge rolls at its own probability, untouched. Odds too large for a double give 1 and not NaN.
- **`FateAccount.ProbabilityOf` takes the tick**, so a snapshot gives a hinge's chance as it would roll that day, and it rises on the day its points become early.
- **Refusals**, the same at the start and live:
  - `The placement of +1 point on 'omen' on tick 1: 'omen' is not a hinge, and this scenario's fate points go only on hinges.`
  - `...: a placement is 1 to 4 points, for or against.`
  - `... would make 5 points there, but at most 4 can stand on one hinge.`
  - `... cannot join the +1 standing there, because points for and against never stand on one hinge together. Withdraw those first.`
- **Replay.** `Check` and `MakeNow` use one check of the account as it stands (`CheckAsItStands`). `MakeNext`, which a replay also goes through, needs neither the limit nor P9: what stands on an anchor yet to roll is never more than `Check` counted, since it counts as if nothing ever rolls. So a live placement can also be refused because one given for a later tick couldn't join it.
  A point placed after its hinge has rolled is too late and costs nothing, as before, unless `Check` refuses it: it still counts the points spent there as standing.
- **The Ember War** (ticket 18's second box) is priced by `"odds": { "perPoint": 2, "limit": 4, "early": { "days": 5, "factor": 1.5 } }`, with 12 points as before. The war lasts 18 days at seed 1, so ADR-0010's 30 days would never count. Each of its eight anchors has a source in the world's own words.
  - The hinge is `the-smoke-at-scorchgate`, at 50%: from 8 Sowing, with a battle at Scorchgate, the Kindler burns the old ash pits and the Vell guard lose 30 morale. It rolled in 1,000 runs out of 1,000, and on tick 7 in 59 of the first 60 (tick 8 in the other). So points placed by tick 2 are early. No other anchor names it.
  - **Seed 1 misses it** (its draw is about 0.59), and an anchor's draw is its own, so the golden run without placements didn't change by a byte and nothing tickets 09 and 10 pin moved. A test compares it with the war without the hinge.
  - Over seeds 1 to 1,000 the Crown wins 50.4% of runs. With one early point for the smoke it wins 35.5%, and with one against 67.3%. With late ones it's 40.3% and 61.6%, and with four early ones 20.9% and 83.1%.
- **Natively and in WebAssembly.** `golden-runs.json` gains `the-ember-war.seed-1.placements.txt`: a point against withdrawn the same day, then one early point for and one late. The smoke rises, the Vell guard break, and the war ends undecided on tick 43. The entry also has `rolledAt`, the exact probability (0.8497788951776651), which `EmberWarFateTests` and `web/scripts/golden.ts` both compare to the last bit. The chronicle alone would hardly show a bit that differed. I changed that number's last digit for a moment, and the browser's check failed.
- **Tests.**
  - `Runs/OddsPlacementTests`: the worked examples, each placement by its own age, the refusals, the limit, the costs, the snapshot's chance, and two probabilities to the last bit against values worked out to 40 digits outside the core.
  - `InventedWorld/EmberWarFateTests`.
  - `Runs/LiveFateReplayTests` also plays both of its slices with the odds price and every anchor a hinge.
  - `Runs/HingeTests` loses the refusal that ticket 13 had there for now, and places by the Ember War's own price.
- **Docs.** design.md §3 (P9) and §2 (the Ember War), `web/README.md`, and the docs of `Placement`, `Run.Place`, `Run.Start` and the snapshot. ADR-0010 and the glossary already had the rules.
- **Wheel of Time check**: it survives. A hinge is any anchor, such as whether a Forsaken is unmasked, and every number is data. Points count more around ta'veren once a weight of fate joins the product.
- **Merge.** Merged `m5-one-world` with tickets 09, 10 and 22, without conflicts. The golden run without placements is theirs to the byte. I regenerated the one with placements and read it: Pell dies with the lamp and the horde loses heart (09), so the Ashen Host scatter on 16 and not 18 Sowing, and the CLI adds `Verdict: none.` (10).
- **Checks**, on the merged tree. Release build with 0 warnings. `dotnet test`: 2,198 passed, none skipped or failed, the target shares and speed checks among them. `baseline/compare-slices.sh` with 100 seeds and batches of 1,000: 900 runs and 9 batches, none differ. In `web/`: typecheck clean, `npm test` 47 passed, `npm run golden` 10 of 10, and `npm run smoke` 43 checks ok.
- **For later tickets:**
  - Any that changes the Ember War now regenerates two golden runs. The second: `run <scenario> --seed 1 --place the-smoke-at-scorchgate:-1@0 --withdraw the-smoke-at-scorchgate@0 --place the-smoke-at-scorchgate:+1@1 --place the-smoke-at-scorchgate:+1@4`. Its `rolledAt` changes only with the price or the placements.
  - 15: the second golden run's withdrawal is on the placement's own day, so its refund stays whole. `MakeNext` is where a withdrawal refunds. `Check` still has to count the most a run can free, so `Lost` must be worked out alike there.
  - 16: for "once the early bonus counts", `OddsPrice` needs a second way to work out the strength, with every placement early. `FatePrice.Describe` has the words for a shift. `--place` already works with the odds price, but its help and errors say percentage points.
  - 17: until it's built, the panel offers ±10 and ±20 on the Ember War, and each click shows the core's refusal. Everything else there works.
  - 18: the hinge, its reach above and the scenario are ready. `EmberWarFateTests` is the place for its test.
