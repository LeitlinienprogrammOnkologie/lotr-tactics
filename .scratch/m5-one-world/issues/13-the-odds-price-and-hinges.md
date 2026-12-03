# 13: The odds price and hinges

**Part:** 5B

**What to build:** A scenario can price Fate's points by odds and mark its hinges (spec, "Data"; ADR-0010; design §3, §4).

**Blocked by:** 04

**Status:** done

- [x] `fate.odds` gives what a point multiplies the odds by, the limit, and the early days and factor. `fate.odds` and `fate.costPer10Points` together is a load error.
- [x] An anchor may be a `hinge`, give its `source`, and name the anchor it `follows` (P10). With the odds price, every anchor needs a source, and a hinge at 0% or 100% is a load error.
- [x] Nothing in a run reads `follows`.
- [x] A scenario with the percentage price plays as before.
- [x] The slices' golden runs, target shares and speed checks, and the browser's golden-run check, pass unchanged.

**Done (agent), 3 December 2026:**

- **The price.** `"fate": { "budget": 12, "odds": { "perPoint": 2, "limit": 4, "early": { "days": 30, "factor": 1.5 } } }` (`ScenarioFile.Fate.cs`), every field needed. `FateRules(Budget, Price)` now holds a `FatePrice` (`Placements/FatePrice.cs`): a `PercentagePrice(CostPer10Points)` or an `OddsPrice(PerPoint, Limit, EarlyDays, EarlyFactor)`. `FateRules.CostOf(shift)` asks the price, and with the odds price a placement of `shift` points costs that many.
- **Its errors.** Both prices, or neither: `fate must say what its points do, with either "costPer10Points" or "odds" and not both.` A missing `costPer10Points` used to be a JSON error naming the field, and this one names it too. `perPoint` must be more than 1, `limit` and `early.days` 1 or more, and `early.factor` 1 or more, where 1 is no bonus. `perPoint` and `factor` must also be finite.
  The ticket doesn't ask for this one: with `odds`, the budget must be a whole number, since placements are whole points and a half could never be spent.
- **The anchor.** `hinge` (false by default), `source` and `follows` are `Anchor.Hinge`, `.Source` and `.Follows` (`ScenarioFile.Hinges.cs`). With the odds price, an anchor without a source, or with a blank one, is an error (`anchors[1].source is needed, because the scenario has fate.odds.`), and so is a hinge at 0 or 1 (`anchors[1].probability must be more than 0 and less than 1 for a hinge, since fate.odds can't move either, but is 1.`). An anchor that's no hinge can still be at either. In a folder the errors name the listed file.
- **`follows`** must name one of the scenario's anchors, in any file, and make no circle (`anchors[1].follows goes round in a circle: 'b' follows 'c', which follows 'b'.`, at the first anchor on it). It need not name a hinge, since a follower can follow a follower, and a hinge may follow an anchor too.
- **With the percentage price, or no `fate`, all three fields are allowed** and none is needed, even a hinge at 0% or 100%. They say what the anchor is, not what Fate pays, so a scenario can be tried with either price without rewriting its anchors.
- **Placing with the odds price is refused for now**, at the start and live, by one `if` in `FateAccount.CheckOnItsOwn`. Without it, `+2` would have shifted a hinge by two percentage points. Ticket 14 takes it out with its test.
- **Why the slices can't have moved.** The percentage price works out the same cost from the same numbers, nothing else in a run read `FateRules` but its budget, and no fixture has any of the new fields. The Ember War's price is untouched.
- **Tests.** `Scenarios/FateDataTests` (prices, their errors, sources, hinges at the ends), `AnchorDataTests` and `ScenarioFolderTests` (the fields, `follows` across arcs, circles, the file an error names). `Runs/HingeTests` plays the four fixtures with each anchor following the next one in the list, with and without a placement, and the chronicle, the rolls and the placements are the same. I made the engine wait for the followed anchor for a moment, and it failed on all four. It also plays the Road without placements under both prices.
  Six golden-run helpers and tests build `new FateRules(1000, new PercentagePrice(1))` or compare with one, so their code changed but not what they check.
- **Docs.** design.md §3 and §4, and the format in `ScenarioFile.cs`, `.Fate.cs`, `.Anchors.cs` and `.Hinges.cs`.
- **Wheel of Time check**: it survives. A source is text in the scenario's own words, so "a Foretelling" serves as well as "Appendix B", and every number of the price is data.
- **Merge.** Merged `m5-one-world` with ticket 01, then with ticket 05, both with no conflicts. The Ember War's golden run is the integration branch's own.
- **Checks.** After the last merge: Release build with 0 warnings. `dotnet test`: 2,084 passed, none skipped or failed, the target shares and speed checks among them. `baseline/compare-slices.sh` with 100 seeds and batches of 1,000: 900 runs and 9 batches, none differ. In `web/`: typecheck clean, `npm test` 46 passed, `npm run golden` 8 of 8, and `npm run smoke` 43 checks ok.
- **For later tickets:**
  - 14: switch on `scenario.Fate.Price is OddsPrice` in `FateAccount`: `CheckOnItsOwn` (±100 there, and remove the refusal), `ProbabilityOf`, `CannotMake` and `Describe`. When the Ember War moves to the odds price, each of its anchors needs a `source`, and its six at probability 1 can't be hinges.
  - 14, 18, 27: a test that settles anchors with ±100 (`Milestone.Play` and its like) does so on `scenario with { Fate = new FateRules(1000, new PercentagePrice(1)) }`. That works for a scenario with the odds price too, since only the loader checks the anchors against it.
  - 16, 17: `Anchor.Follows` can be followed up to its root without a check for circles. The root need not be a hinge.
