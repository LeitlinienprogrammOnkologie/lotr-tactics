# 11: Rohan and the Ents anchors

**What to build:** The scenario's anchors, each a book event with preconditions, effects, a base probability and a template in our own words (spec, "Map and scenario data", candidate anchors).

- Aragorn, Legolas and Gimli meet Gandalf in the eaves of Fangorn, from 1 March. They join him, and his goal becomes swaying Rohan.
- Éomer is arrested at Gríma's word on his return to Edoras, held by Gríma's company.
- Gandalf heals Théoden at Edoras (2 March):
  - Théoden and Éomer go free
  - the éoreds appear, led by Théoden, to protect the Hornburg
  - Gandalf, Aragorn, Legolas and Gimli join the king's company
  - Gríma's goal becomes reaching Isengard
- Saruman's host marches from Isengard, so that it leaves on 2 March.
- The Ents march on Isengard: Fangorn is on the good side and Treebeard is at Derndingle, from a date that sends them on 2 March at the earliest. This adds the Ents' army at Derndingle, led by Treebeard, to capture Isengard.
- Helm's Deep's six anchors, with the Huorns gathering now also needing Fangorn on the good side.
- Possibly one non-canonical near-zero anchor that uses the shift-disposition effect, for Fate to raise.

**Blocked by:** 10

**Status:** done

- [x] Each anchor has a test showing it fires under its preconditions and applies its effects, as milestone 2's per-anchor tests do.
- [x] Each skipped effect is noted, for example freeing Éomer when he was never arrested.
- [x] `docs/m3-anchors.md` describes every anchor, its preconditions and base probability, with the reasoning and its Appendix B or chapter source. An anchor review list test pins the list, as `HelmsDeepAnchorReviewListTests` does.
- [x] A batch over 1,000 seeds shows the canonical chain happening in a meaningful share of runs:
  - the Ents march
  - Théoden is freed
  - Isengard is taken
  - the Huorns come
  
  The shares are recorded for ticket 14.
- [x] The scenario's golden run is regenerated, and a second golden run with fate placements is added.
- [ ] The user reviews the anchor list and probabilities. The tuning ticket starts from what they approve.

## Comments

**Done (agent):**

- **New effect, `rewriteArmyGoals`** (generic vocabulary, ADR-0005; doc comment in `ScenarioFile.ArmyEffects.cs`): `{ "kind": "rewriteArmyGoals", "army": "army-id", "goals": [ ... ] }`. `goals` is required and may be empty, written as an army's goals are (place goals only: "has a kind an army cannot strive for yet" otherwise). The army is one the scenario or an anchor fields ("names 'x', which is not one of the scenario's armies"), and `CheckCaptureGoals` checks its capture goals against the army's faction, as for `addArmy`. Record `RewriteArmyGoals(Army, Goals) : ArmyEffect` in `Anchors/AnchorEffect.cs`. `AnchorEngine.Apply` replaces the army's `Goals` where it stands; an army not in the run is skipped and noted through the existing `ArmyEffect` fallback, and the anchor is known to the army's faction like any army effect. No entry of its own. The army marches by its new goals from its next march: the same day for an anchor that fires while companies travel, since armies march after them, and the next day otherwise. Tests: `Armies/ArmyAnchorEffectTests` (a holding army sent out, a skipped rewrite, an anchor-added army's goals rewritten, six load errors). Design §4 lists it.
- **Anchors** (`data/scenarios/rohan-and-the-ents.json`, reviewed in `docs/m3-anchors.md`), in scenario order, with what they did over seeds 1–1,000 (rolled / fired), then 1,001–2,000:
  1. `three-hunters-meet-gandalf`, 95%: Gandalf, Aragorn, Legolas and Gimli at the edge of Fangorn, from 1 March. The three join Gandalf's company; Gandalf's goal becomes `swayFaction rohan`, the three's `reachPlace edoras`. Rolls the morning of 1 March, so they ride that day and reach Edoras on the evening of the 2nd. 100/95.1; 100/94.0.
  2. `eomer-arrested`, 90%: Éomer and Gríma at Edoras, `notFired gandalf-heals-theoden`. Éomer `subdued` by Gríma's company. Rolls the evening of 1 March. He escapes on his own about one day in six (stealth 4 against perception 7). 100/89.2; 100/89.7.
  3. `sarumans-host-marches`, 95%: `armyAt uruk-hai isengard`, from 1 March. `rewriteArmyGoals` of the Uruk-hai and the Dunlendings to `capturePlace hornburg`. Rolls the evening of 1 March, so they leave on 2 March, fight at the Fords that evening and besiege the Hornburg on the 3rd. Known to Isengard alone. 100/95.4; 100/94.9.
  4. `gandalf-heals-theoden`, 90%: Gandalf at Edoras. In order: Théoden `active` (frees him, `dominationEnds`), his will +30 and hope +45 (to Helm's Deep's 80/75), Éomer `active` (skipped and noted where he was never arrested or got away: 22.8% of runs), Éomer, Gandalf, Aragorn, Legolas and Gimli join the king's company, all seven of it `protectPlace hornburg`, Gríma `reachPlace isengard`, and `addArmy eoreds` ("Théoden's éoreds", 1,000, morale 90, pace 0.75, led by Théoden, at Edoras, `protectPlace hornburg` **weight 4**). Rolls the evening of 2 March (the ride takes the whole day), so the éoreds ride on the 3rd and reach the Hornburg on the 4th, a day later than in Helm's Deep. 95.1/85.4; 94.0/83.5.
  5. `ents-march`, 90%: `onSide fangorn good`, Treebeard at Derndingle, from **2 March** (not 1 March: with an `atPlace` precondition the anchor rolls in the morning, so "from 2 March" is exactly "the Ents leave on 2 March at the earliest", and the window also keeps a 1 March morning roll out if ticket 14's tuning ever brings Fangorn in on 30 February). Adds `ents` ("The Ents", Fangorn, 3,000, morale 100, pace 1, led by Treebeard, at Derndingle, `capturePlace isengard`), then Treebeard `leaveCompany`, Merry `leaveCompany` and Pippin `joinCompany` Merry. It rolls the morning after Fangorn joins the good side: 2 March in 375 runs, 3 March in 505, 4 March in 92. The army marches that day and reaches Isengard that evening. 98.2/90.0; 98.5/87.3.
  6. `second-battle-of-the-fords`, 95%: Helm's Deep's. 82.8/77.7; 85.9/82.4.
  7. `gandalf-seeks-erkenbrand`, 95%: Helm's Deep's, plus `fired gandalf-heals-theoden` (Gandalf leaves the king on the ride west, and there is no ride without the healing). 65.8/62.3; 68.6/65.5.
  8. `ents-break-isengard`, 95%: `fired sarumans-host-marches`, `armyAt ents isengard`, `battleAt isengard`. `removeArmy isengard-garrison`, `removeArmy tree-fellers`, Treebeard `holdPlace isengard` (which also makes the firing known to Fangorn as well as Isengard). Rolls at the end of the Ents' first day at Isengard, which is the day they march. 85.8/82.6; 82.8/78.3.
  9. `huorns-gather`, 95%: Helm's Deep's, plus `onSide fangorn good`. 93.7/88.0; 93.6/89.6.
  10. `dawn-at-the-hornburg`, 95%: Helm's Deep's. 60.7/58.2; 63.8/59.8.
  11. `huorns-swallow-the-host`, 95%: Helm's Deep's. 53.5/50.2; 56.9/53.9.
  12. `hornburg-stormed`, 2%, no canonical basis: Helm's Deep's. Its `adjustArmy eoreds` is skipped and noted where the king was never healed. 95.4/2.0; 94.9/2.1.
  13. `entmoot-turns-away`, 2%, no canonical basis: Treebeard at Derndingle, `onSide fangorn neutral`, from 1 March. `shiftDisposition fangorn -40`. Rolls the morning of 1 March in every run; firing, it keeps the Ents home until 5 March at the soonest. 100/2.7; 100/2.3.
- **Decisions, with the reasons in `docs/m3-anchors.md`:**
  - **Saruman simply stays** in Isengard, active, holding it by his own goal; the breaking anchor has no effect on him, and its text says only that nothing is left standing but Orthanc. Subdued by Treebeard's company, he would make an escape contest a day (stealth 6 against perception 8, about one in four): tried, he got away in about 45% of the runs he was taken in. Staying, he is overrun now and then while the Ents hold Isengard: he fell in 12.4% of runs and was taken in 1.3%, about half of it in the battle's first round, before the anchor rolls.
  - **The tree-fellers go in the same anchor.** The Ents never fight at the eaves: an army decides only at places it stands at and battles are fought only where armies stand at the end of a day, so the Ents pass the fellers on the way. Over seeds 1–1,000 no battle was fought at the eaves.
  - **Merry and Pippin are left at Derndingle** when the Ents march, and follow Treebeard (their sway goal) the next day. In his company they stood at the battle at Isengard on its first day and fell there in 11.5% (Merry) and 16.6% (Pippin) of runs; left behind, 2.0% and 1.7%. Treebeard leaves his company first, so each company's name stays true: "Treebeard" and "Merry" (with Pippin). "Treebeard and the hobbits" is gone from the day the Ents march.
  - **The éoreds' goal weight is 4.** They appear at the end of 2 March, after Rohan has seen the host at the Fords. At weight 1 army caution kept them at Edoras in 814 of 854 healed runs; at 4 they reach the Hornburg on 4 March in 844 of 854.
  - **Gríma isn't overrun at Edoras:** the éoreds appear at the end of the day, and the next morning companies move before armies, so he is gone first. Over seeds 1–1,000 he was never overrun at Edoras or on his way, so no data or effect change was needed. He reaches Isengard on 6 March (a day after Appendix B's 5 March, ticket 09's uncalibrated flight), and the Ents there overran him in 5.3% of runs.
  - **The canonical end needs the host gone too** (`fired sarumans-host-marches`), so the Ents don't "break" an Isengard the whole host still holds.
- **Templates** (in our own words): `armyAppears`, `armyRemoved`, `effectSkipped` ("{date}: {anchor}, but {subject} can play no part in it.", which reads with anchor names written as clauses) and `restored` (needed by the change-state effects, never written in this slice). `subdued` now reads "is seized and held prisoner by" and `escape` "is out of the hands of {company}, and free again", since the anchors use them for the arrest and the king's freeing of Éomer.
- **Batch, seeds 1–1,000** (`lotr-tactics batch data/scenarios/rohan-and-the-ents.json`, about 2.5 s): `isengard-broken` 44.3% (432 on 4 March), `hornburg-falls` 37.2%, `out-of-time` 18.5%; seeds 1,001–2,000: 45.4 / 35.1 / 19.5. The chain: the Ents march 90.0%, Théoden freed 85.4%, Isengard taken by Fangorn 85.5%, the Huorns come 88.0%. Fangorn ends good in 98.7%, Rohan in 100%; Rohan's leader is succeeded in 8.4% (Théoden falling at the Hornburg).
- **Fate**, over seeds 1–1,000 (broken / falls / undecided): none 44.3/37.2/18.5; Ents' march −50 19.3/37.2/43.5 (−25 points on the canonical end; spec wants at least 15); healing −50 20.7/69.2/10.1 (+32 on the Hornburg falling; spec wants at least 10); healing +10 50.2/30.3/19.5; host −50 22.0/16.7/61.3; Huorns −50 20.8/37.2/42.0; Entmoot turning away +50 32.5/37.2/30.3 with Fangorn good 81.0%; storming +50 19.6/68.5/11.9.
- **Golden runs**: `rohan-and-the-ents.seed-1.txt` regenerated (`dotnet run --project src/LotrTactics.Cli -- run data/scenarios/rohan-and-the-ents.json --seed 1 > ...` from Git Bash). At seed 1 the healing misses, so no help comes at dawn and the Hornburg falls on 4 March, while the Ents break Isengard on the 3rd. New: `rohan-and-the-ents.seed-1.placements.txt` (`RohanAndTheEntsFateGoldenRunTests`), with `--place gandalf-heals-theoden:+10@0 --place entmoot-turns-away:+30@0 --withdraw entmoot-turns-away@1 --place huorns-gather:-50@2 --place ents-march:+10@4`: the king is healed, the Huorns stay away, help comes at dawn but the host isn't swallowed, and the siege runs on to 7 March; the last placement comes too late and costs nothing. Both are in `golden-runs.json`, and `npm run golden` in `web/` plays all six through the WebAssembly core: all match. Milestones 1 and 2's golden runs are unchanged.
- **Seams under test**: loading the scenario and `Run.Start`/`SimulateTick`/`Run.Complete` with fate placements, and `Program.Run` for the goldens. `RohanAndTheEnts` gained `Play`, `PlayUntilRolled` and `PlayUntilTick`, like `HelmsDeep`. Per anchor: `ThreeHuntersMeetGandalfTests`, `EomerArrestedTests`, `SarumansHostMarchesTests`, `GandalfHealsTheodenTests` (including Gríma leaving Edoras before the éoreds over 100 seeds), `EntsMarchTests`, `EntsBreakIsengardTests` (including the whole chain ending `isengard-broken` on 4 March), `RohanAndTheEntsHelmsDeepAnchorTests` (the six, with the healing and Fangorn's side required, and the storming's skipped effect on the éoreds) and `EntmootTurnsAwayTests`. `RohanAndTheEntsAnchorReviewListTests` pins `docs/m3-anchors.md`. `RohanAndTheEntsCanonicalChainTests` checks the chain over seeds 1–1,000 with wide bounds (each link 45–99%, Isengard taken 60–99%, every ending happening), not the milestone's targets.
- **Suite**: 1,550 passed and 6 skipped for missing map layers, 1,556 in all, 52 of them new.
- **For ticket 14:**
  - Against the targets: the canonical end (44.3%) is just short of 45–65% but the most common ending; the Hornburg falls too often (37.2% against 15–35%); time is fine (18.5%); Fangorn ends good far too often (98.7% against 65–85%); Rohan is fine (100%).
  - The Hornburg's falls come mostly from runs without the healing (no ride, so no help at dawn) or without the Fords (Erkenbrand fell or retreated with his riders), as in Helm's Deep. Levers: the healing (90%), the meeting (95%), the éoreds' weight.
  - Fangorn: harm and the hobbits aren't tuned yet, and once good, Treebeard's pull holds it there. `entmoot-turns-away` (2%) only matters under Fate.
  - Character losses at these values: Théoden 8.7%, Háma 9.3%, Gamling 22.9%, Éomer 4.5% at the Hornburg (Helm's Deep's battle rules), Saruman 12.4% and Gríma 3.3% to the Ents at Isengard, Treebeard 1.4%, Merry 2.0%, Pippin 1.7%.
  - The spec's two Fate checks already hold (above), so ticket 14 can pin them in a test as it tunes.
- **For ticket 13 (viewer)**: the anchor-added armies are `eoreds` (Rohan), `ents` and `huorns` (Fangorn) and `westfold-footmen` (Rohan). Companies formed during a run: "Treebeard" (id `treebeard`) and "Merry" (id `merry`, with Pippin) from the Ents' march; "Treebeard and the hobbits" and "Gandalf" are gone once their members leave (the three hunters join Gandalf on 1 March, and all four join the king's company on the healing). Théoden's freeing is a `dominationEnds` entry, Éomer's arrest a `subdued` entry and his release an `escape` entry.
- Left open: the user's review of the anchor list and probabilities. The caller will show them `docs/m3-anchors.md` when the milestone is done, and ticket 14 tunes from it.
