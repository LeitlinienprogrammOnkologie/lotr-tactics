# 15: Helm's Deep anchors

**What to build:** The book events of the Westfold war become anchors with preconditions and base probabilities (spec, "Map and scenario data"; ADR-0001):
- the second battle of the Fords of Isen scattering the Westfold's defenders
- Gandalf leaving the king's company to seek Erkenbrand
- the Huorns gathering at the mouth of the Deeping-coomb
- Gandalf and Erkenbrand arriving at dawn
- the Huorns swallowing the broken host
- a non-canonical anchor with a near-zero base probability, such as Isengard breaching the Hornburg's gate, for Fate to raise

Each anchor's description and chronicle text is in our own words.

**Blocked by:** 10, 11, 14

**Status:** done

- [x] Each anchor has a test showing it rolls when its preconditions arise, applies its effects when it fires, and never rolls when they don't arise. Prior art: milestone 1's per-anchor tests.
- [x] An anchor review list test lists every anchor with its preconditions, base probability and canonical basis, for the user to review (design §13). A milestone document describes the anchors.
- [x] Fate placements on these anchors work from the CLI, and the golden run with placements is pinned.
- [x] The golden runs are regenerated from real runs, and the change is explained.

## Comments

**Done (agent):**

- **Anchors** (`data/scenarios/helms-deep.json`, reviewed in `docs/m2-anchors.md`), in scenario order:
  1. `second-battle-of-the-fords`, 95%: battle at the Fords, Erkenbrand there and free, to 2 March. Moves Erkenbrand to the Westfold and makes him hold it, so he is cut off from the Deep. Known to Rohan.
  2. `gandalf-seeks-erkenbrand`, 95%: 1 fired, Erkenbrand in the Westfold, from 3 March. Gandalf joins Erkenbrand's company (so he misses the first day of the siege) and holds the Westfold. Rolls at the start of 3 March, while Erkenbrand's company stands there. Known to Rohan and the Free Peoples.
  3. `huorns-gather`, 90%: battle at the Hornburg (the end of 3 March in every run). Adds `huorns`, "The Huorns", 2,000, morale 100, at Helm's Dike, holding it, for a new faction **`fangorn`** ("Fangorn", +100, no members). Known to Fangorn alone; nobody sights them either, since a place sees only along its routes, not into the next place.
  4. `dawn-at-the-hornburg`, 90%: 2 fired, battle at the Hornburg, from 4 March, 6 not fired. Erkenbrand joins Gandalf, both protect the Hornburg, adds `westfold-footmen`, "Erkenbrand's footmen", 1,000, morale 90, at the Hornburg, **led by Gandalf** (a character leads at most one army, and Erkenbrand leads the Westfold riders), and the Uruk-hai and Dunlendings lose 20 morale each. Known to all three warring factions.
  5. `huorns-swallow-the-host`, 90%: 3 and 4 fired, battle at the Hornburg. Removes `uruk-hai` and `dunlendings` and rewrites Théoden's and Gandalf's goals to reach Isengard (the books' next step, which also makes the firing known to Rohan and the Free Peoples: ticket 10's knowers rule would otherwise tell only Isengard). Rolls the same day as 4, so the run ends on 4 March with `hornburg-holds`, the books' date. Anchor-removed armies don't count as broken (ticket 05).
  6. `hornburg-stormed`, 2%, no canonical basis: battle at the Hornburg, to 3 March. Garrison -200 strength and -50 morale, éoreds -40 morale, Uruk-hai +10. The defenders break on 4 March and the Hornburg falls that evening, and 4 never rolls.
- **Templates**: `effectSkipped`, `armyAppears` and `armyRemoved` added; every anchor text is in our own words. The swallowing and storming texts don't name Théoden or Erkenbrand as doing anything, since either may have fallen by then.
- **No engine change.** Every army still has a single goal (the Huorns hold the Dike, the footmen protect the Hornburg), so ticket 14's oscillation with two place goals never comes up and I didn't fix it. Characters' goals are rewritten, never an army's.
- **Batch, seeds 1–1,000** (`lotr-tactics batch data/scenarios/helms-deep.json`, under 3 s): endings `hornburg-holds` 554 (55.4%), `hornburg-falls` 295 (29.5%), `out-of-time` 151 (15.1%); seeds 1,001–2,000 give 57.0 / 30.4 / 12.6. Anchors rolled/fired: Fords 87.9/82.6, Gandalf 82.6/78.3, Huorns gather 100/89.5, dawn 76.6/70.5, swallow 62.7/55.4, stormed 100/2.0. Captures: Fords of Isen 99.6%, Hornburg 29.5%, Edge of Fangorn 2.0%, others 0. Broken: Westfold riders 100%, garrison 52.7%, éoreds 36.0%, Uruk-hai, Dunlendings, Huorns and footmen 0%.
- **Fate** moves it a lot: Huorns certain (1 point) gives 62.4% holds; Huorns never (9) 0% holds and 70.5% undecided; dawn certain (1) 60.1% holds and 23.4% falls; dawn never (9) 100% falls; storming +50 (5) 26.2% holds and 66.4% falls.
- **For ticket 16**: the chain needs five anchors to fire, hence probabilities of 90–95%. The biggest leak is anchor 1 not rolling in 12% of runs, mostly because the Westfold riders fell back instead of routing, taking Erkenbrand with them. The undecided share comes from help arriving without the swallowing, since the battle rules alone never break the host. The Huorns' strength, the footmen's numbers and the morale effects are first guesses.
- **Seams under test**: loading the scenario and `Run.Start`/`SimulateTick`/`Run.Complete` with fate placements (`GoldenRuns/SecondBattleOfTheFordsTests`, `GandalfSeeksErkenbrandTests`, `HuornsTests` (gather and swallow), `DawnAtTheHornburgTests`, `HornburgStormedTests`; each shows the anchor rolling when its preconditions arise, its effects when it fires, and that it never rolls when they don't, some with a scenario in which the host holds Isengard instead), `HelmsDeepAnchorReviewListTests` on `docs/m2-anchors.md`, and `Program.Run` for the goldens. `HelmsDeep` gained `Play`, `PlayUntilRolled`, `PlayUntilTick` and `DateOf`, like `Milestone`.
- **Golden runs**: `helms-deep.seed-1.txt` was regenerated with `dotnet run --project src/LotrTactics.Cli -- run data/scenarios/helms-deep.json --seed 1 > ...`. Seed 1 now plays the canonical chain and the Hornburg holds on 4 March, where it used to fall on 6 March. The new `helms-deep.seed-1.placements.txt` (`HelmsDeepFateGoldenRunTests`) adds `--place hornburg-stormed:+30 --withdraw hornburg-stormed@1 --place huorns-gather:-50@1 --place dawn-at-the-hornburg:+10@3`, which keeps the Huorns away: help comes, but the siege runs on to the date cap. Milestone 1's golden runs are unchanged. The cast test now expects the fourth faction. Design §14 lists the anchors. The whole suite passes (1,045, 4 skipped for missing map layers).
