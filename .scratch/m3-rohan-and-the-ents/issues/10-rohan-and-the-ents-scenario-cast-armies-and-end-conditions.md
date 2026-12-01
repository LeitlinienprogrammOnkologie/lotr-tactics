# 10: Rohan and the Ents scenario: cast, factions, armies and end conditions

**What to build:** The milestone scenario, `data/scenarios/rohan-and-the-ents.json`, plays without anchors yet (spec, "Scope and slice" and "Map and scenario data"). It runs on the Fangorn and the Westfold map from **30 February 3019** to a date cap on **7 March 3019**, with dates checked against Appendix B. All chronicle templates are in our own words.

**Factions:**
- Rohan: good at +80, led by Théoden then Éomer, with a resistance, caring about its Westfold places.
- Isengard: fixed at −100, led by Saruman.
- Free Peoples: fixed at +100.
- Fangorn: neutral at about +40, led by Treebeard, with a resistance, caring about the edge of Fangorn, Derndingle and the western eaves.

**Cast and starting places:**
- Treebeard, Merry and Pippin at Derndingle. The hobbits are envoys to Fangorn.
- Gandalf, Aragorn, Legolas, Gimli and Éomer at the edge of Fangorn.
- Théoden at Edoras, dominated by Gríma, with Háma. Gríma is an envoy to Rohan.
- Gamling in the Hornburg, Erkenbrand at the Fords and Saruman in Isengard.

**Armies:**
- Saruman's Uruk-hai and Dunlendings holding Isengard.
- Isengard's garrison.
- Saruman's tree-fellers at the western eaves.
- The Hornburg's garrison under Gamling.
- Erkenbrand's Westfold riders at the Fords.

**End conditions:**
- the Hornburg owned by Isengard
- Isengard's armies broken
- the date cap

**Blocked by:** 02, 05, 06, 07, 09

**Status:** done

- [x] The scenario loads and completes over many seeds, ending by one of its end conditions or the ending rule.
- [x] A cast test checks:
  - characters, factions, dispositions, fixed flags, sides, leaders and successions
  - resistances and cares
  - Théoden's dominator
  - armies, owners and fortifications
- [x] A golden-run test pins one seed's chronicle, generated from a real run through the CLI.
- [x] Without anchors, a batch test shows the following in most runs:
  - the tree-fellers' harm and the hobbits' contests move Fangorn toward good
  - Théoden stays dominated and Rohan stays on the good side
  - the host stays in Isengard
- [x] Strengths start from Helm's Deep's. The Ents' and tree-fellers' starting strengths, and the reasons for them, are noted for the tuning document.
- [x] Every army has one place goal (milestone 2's oscillation lesson).
- [x] No Middle-earth content enters the engine. `EngineContentTests` gains the new names (Fangorn, Treebeard, Gríma, Derndingle, Entmoot and so on).
- [x] Design §14 records the slice.

## Comments

**Done (agent):**

- **Scenario**: `data/scenarios/rohan-and-the-ents.json`, on `data/maps/fangorn-and-the-westfold.json` and the Shire calendar, from **30 February 3019** (tick 0) to a date cap on **7 March 3019** (`out-of-time`, tick 7). The date cap is checked after the sway phase, so a run that reaches it has eight sway phases. Appendix B, February and March 3019: on 29 February Merry and Pippin met Treebeard and spent the night at Wellinghall; on 30 February the Entmoot began at Derndingle, and Éomer met Aragorn, Legolas and Gimli on the plains; on 1 March the three met Gandalf in Fangorn; on 2 March Gandalf healed Théoden, the Entmoot ended and the Ents reached Isengard that night; on 3 March the battle of the Hornburg began. There are no anchors yet (ticket 11). `fate` is 12 points at 1 per 10. `detection`, `contests` and `battles` are Helm's Deep's, written out in full (`battleDanger` 1). Every template is in our own words, and only the templates the scenario needs are there: no `armyAppears`, `armyRemoved` or `effectSkipped` until ticket 11's anchors need them.
- **Factions**, in Helm's Deep's order:
  - `rohan`, "Rohan": +80, members `theoden eomer gamling hama erkenbrand`, `"leader": "theoden"`, `"succession": ["eomer"]`, `"resistance": 5`, and `"cares"` for its six places, the ones it owns: `edoras`, `westfold`, `helms-dike`, `hornburg`, `helms-deep`, `fords-of-isen`.
  - `free-peoples`, "The Free Peoples": +100, `"fixed": true`, members `gandalf aragorn legolas gimli merry pippin`, no leader. Merry and Pippin are in it so that they're on the good side: a neutral envoy makes no contest.
  - `isengard`, "Isengard": −100, `"fixed": true`, members `saruman grima`, `"leader": "saruman"`, no succession.
  - `fangorn`, "Fangorn": +40, members `treebeard`, `"leader": "treebeard"`, `"resistance": 6`, `"cares"` for `edge-of-fangorn`, `derndingle` and `western-eaves`.
- **Cast and companies** (ids for ticket 11):
  - `treebeards-company`, "Treebeard and the hobbits" (`treebeard`, `merry`, `pippin`), at Derndingle. Treebeard has `holdPlace` derndingle; Merry and Pippin have `swayFaction` fangorn. Since they travel in the leader's company, their goal leads nowhere of its own, and they contest wherever his company stands (ticket 06's note). Once ticket 11's Ents' army is led by Treebeard, his company follows it, so the hobbits ride to Isengard with the Ents, as in the books.
  - `gandalfs-company`, "Gandalf"; `three-hunters`, "Aragorn, Legolas and Gimli"; and `eomers-company`, "Éomer", all at the edge of Fangorn. Gandalf and the three have `reachPlace` edge-of-fangorn, so they wait there for ticket 11's meeting on 1 March. Éomer has `reachPlace` edoras: he sets out on 30 February and arrives on 1 March, as ticket 09 calibrated.
  - `kings-company`, "Théoden's company" (`theoden`, `hama`), at Edoras, both with `holdPlace` edoras. Théoden has `"dominatedBy": "grima"`.
  - `grimas-company`, "Gríma", alone at Edoras, with `swayFaction` rohan. No army stands at Edoras, so he isn't overrun, and no one has a hunt goal, so no one falls upon him.
  - `gamlings-company` at the Hornburg (`holdPlace` hornburg), `erkenbrands-company` at the Fords (`protectPlace` hornburg, as in Helm's Deep) and `sarumans-company` at Isengard (`holdPlace` isengard).
  - Ratings: Helm's Deep's for its ten, milestone 1's for Merry (persuasion 5) and Pippin (4). Treebeard: prowess 9, stealth 5, perception 8, leadership 8, persuasion 6. Gríma: prowess 3, stealth 7, perception 7, leadership 3, persuasion 7, a practised tongue but no wizard's. Théoden's pools are low (will 50, hope 30) for a king under Gríma's counsel, where Helm's Deep's healed Théoden has 80 and 75. Ticket 11's healing can restore them with `adjustPool`. Nothing in the engine reads hope yet.
- **Places**: Rohan owns its six, with Helm's Deep's fortifications (Edoras 1, Helm's Dike 1, the Hornburg 4, Helm's Deep 2). Isengard owns Nan Curunír, Isengard (5) and the western eaves. Fangorn owns the edge of Fangorn and Derndingle. Derndingle and the western eaves are open (0). The reasons for the owners:
  - Derndingle is Fangorn's, so the Ents' army appearing there (ticket 11) doesn't take it with a capture entry, as it would an unowned place.
  - The western eaves are Isengard's, the felling ground its Orcs have made their own. If they were unowned, the tree-fellers would take them on the first day. If they were Fangorn's, the fellers would take them the day after Fangorn joins the good side, since a neutral's place is taken by no one but a good faction's is. As Isengard's, the Ents take them back once they have beaten the fellers there.
- **Armies**, each with one place goal (`holdPlace`), no army with a leader but Rohan's:
  - `uruk-hai`, "Saruman's Uruk-hai", 7,000, morale 90, and `dunlendings`, "Saruman's Dunlendings", 3,000, morale 75, at Isengard, holding it.
  - `isengard-garrison`, "The garrison of Isengard", 500, morale 70, holding Isengard.
  - `tree-fellers`, "Saruman's tree-fellers", 500, morale 60, holding the western eaves.
  - `hornburg-garrison`, "The Hornburg's garrison", 1,000, morale 75, led by Gamling, holding the Hornburg, and `westfold-riders`, "Erkenbrand's Westfold riders", 1,000, morale 70, led by Erkenbrand, holding the Fords.
- **Why these strengths** (for the tuning document):
  - The host and Rohan's two armies are Helm's Deep's, as its tuning left them (the reasons are in milestone 2's ticket 14). The cast test checks that they match Helm's Deep's.
  - The garrison: the books have Isengard all but emptied when the host marched, with a guard of Orcs left behind. So it's 500 at morale 70, sheltered by Isengard's fortifications of 5, which divide its losses by 3.5.
  - The tree-fellers: a felling party of Orcs, set to work rather than to war, so 500 at morale 60. Their strength doesn't decide whether they stay at the eaves to harm Fangorn: with no hostile army in their faction's beliefs nearby, 100 and 200 stayed in every run too. It matters only once the Ents come through the eaves.
  - The Ents (ticket 11), for their might and not their number, which was about fifty. To break the garrison at Isengard in a day or two: with a casualty rate of 0.1, Treebeard's leadership of 8 (×1.4), the walls (÷3.5) and the garrison at morale 70 breaking below 30 (40% lost), 2,500 at morale 100 break it in two rounds and 5,000 in one. I suggest starting at 3,000, morale 100. A garrison that breaks and **retreats** stays in the run, and `armiesBroken` counts only armies gone (routed, destroyed or removed). So the canonical end may need the garrison to rout, which it does with nowhere to retreat or below morale 10, or an anchor to remove what's left.
- **Sway**: `"sway": { "leaderPull": 2, "envoyShift": 5, "harmShift": 5 }`. The envoy and harm shifts are the engine's defaults. The pull is 2, not 5:
  - Gríma's persuasion of 7 meets Háma's 4 on 30 February and Éomer's 5 once he's at Edoras, so Gríma wins about three contests in four. With the dominated king pulling toward evil as well, Rohan, at +80, leaves the good side once it falls below +30.
  - Over seeds 1–1,000 without anchors, Rohan ended on the good side in 0.9% of runs at a pull of 5, 33.6% at 3, 66.5% at 2 and 100% at 1.
  - At 2, the slice keeps the spec's danger, a king held by a traitor's counsel taking his people out of the war, in a third of the runs without Gandalf, and Gandalf's healing on 2 March should leave Rohan good in nearly every run (spec target: at least 90%).
  - Design §16 records the exception.
- **Without anchors**, over seeds 1–1,000:
  - Every run ends `out-of-time`. Nothing is captured, and no army is broken.
  - Fangorn joins the good side in every run. Over seeds 1–200, it joined on 1 March in 81 runs, on 2 March in 107 and on 3 March in 12. The tree-fellers' harm alone, +5 a day from +40, takes it to +60 on 3 March. The hobbits alone win about 0.65 contests a day against a resistance of 6.
  - Rohan ends good in 66.5% of runs and neutral in 33.5%. Théoden stays dominated, and the host stays in Isengard, in every run.
  - 1,000 runs take about 2 s through the `batch` command.
- **Seams under test**: loading the scenario and `Run.Start`/`SimulateTick`/`Run.Complete` (`GoldenRuns/`):
  - `RohanAndTheEntsTests`: the calendar, map and dates, and 200 seeds each ending on an end condition or the ending rule.
  - `RohanAndTheEntsCastTests`: factions with dispositions, fixed flags and sides; leaders and successions (in data and in the run); resistances and cares; where everyone starts and who travels with whom; Théoden dominated by Gríma (in data and in the run) and the envoys; armies with places, leaders and their one hold goal; strengths and morale from Helm's Deep's; owners and fortifications; no Rohan army with Gríma and no good army on Fangorn's lands; and end conditions and fate.
  - `RohanAndTheEntsWithoutAnchorsTests`, on the scenario with its anchors taken out (`Scenario with { Anchors = [] }`), so ticket 11's anchors leave it alone. Over 300 seeds:
    - Fangorn ends good, and joins by 2 March, in at least 80% of runs.
    - With the hobbits' goals taken out, the fellers move it exactly the harm shift a day and bring it to good on 3 March.
    - With the fellers taken out, the hobbits alone move it by 2 March in at least 80% of runs.
    - Théoden ends dominated by Gríma and Rohan below +80 in every run, and Rohan ends good in more than half.
    - Isengard's armies stay where they started in at least 80% of runs.
  - `Program.Run`: `RohanAndTheEntsGoldenRunTests` pins `rohan-and-the-ents.seed-1.txt`, the chronicle, the army lines and the faction lines. It was generated with `dotnet run --project src/LotrTactics.Cli -- run data/scenarios/rohan-and-the-ents.json --seed 1 > tests/LotrTactics.Tests/GoldenRuns/rohan-and-the-ents.seed-1.txt` from Git Bash, and is in `golden-runs.json`. `npm run golden` plays all five golden runs through the WebAssembly core, and they match.
  - `ScenarioTextTests`' slice scenarios gain this one.
  - `EngineContentTests` gains Treebeard, Ent, Ents, Entmoot, Entwash, Derndingle, Wellinghall, Grima, Gríma, Wormtongue, Orthanc and Meduseld. Fangorn was there already.
  - The whole suite passes: 1,493 passed and 6 skipped for missing map layers, 1,499 in all, 22 of them new. Milestones 1 and 2's golden runs, target shares and speed checks are unchanged.
- **For ticket 11**:
  - No anchor effect rewrites an army's goals. The host holds Isengard by `holdPlace`, so its march on 2 March needs one of these: a new effect, `removeArmy` of the holding host and `addArmy` of a marching one under new ids (ids are unique among armies and companies), or another design.
  - For the Ents to reach Isengard on 2 March, their anchor must fire before the armies march that day: an anchor with an `atPlace` precondition rolls while companies travel. Fangorn is on the good side at the start of 2 March only in the runs where it joined on 1 March, about 40% now. Ticket 14 tunes when it joins.
  - The Ents' way to Isengard passes the western eaves, where the tree-fellers stand.
  - Gríma argues against Rohan's best active character at Edoras, the leader included. Once Gandalf (persuasion 10) is there and Gríma still is, Gandalf is the rival. Freeing Théoden is `{ "kind": "changeState", "character": "theoden", "state": "active" }`, which writes `dominationEnds` (ticket 05's note).
  - Éomer's arrest: a captive held by a company with no captor opposed to them walks free (ticket 02). So only Gríma's company can hold him, and he would go wherever Gríma's company goes.
  - Gandalf and the three hunters are separate companies at the edge of Fangorn, so their meeting can be `joinCompany`.
  - The Helm's Deep anchors' place, army and character ids carry over. They were written for a run that starts on 2 March with the king's company and its éoreds riding from Edoras. Here Théoden is dominated, the éoreds don't exist until the healing, and Théoden, Háma, Gandalf and the three hunters have other goals.
- **For ticket 14**:
  - The sway values above.
  - Gríma's persuasion (7) and Háma's (4).
  - Fangorn's resistance (6) against Merry's 5 and Pippin's 4.
  - The Ents' and garrison's strengths.
  - The pull at 2 still shows in this slice, since Rohan drifts in every run without anchors.
- Docs: design §14 records the slice, with what happens without anchors. §16's leader's-pull row notes 2 in this scenario, and why.
- Open: no batch speed check or target shares for this scenario yet (ticket 14), and no Fate golden run (ticket 11, once there are anchors to place on).
