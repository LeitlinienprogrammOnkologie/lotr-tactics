# Milestone 3: Rohan and the Ents (faction leaders and swaying)

**Status:** done

## Problem Statement

Milestones 1 and 2 play the Ring's flight and a siege, but every faction's disposition is fixed from the first day to the last. Nobody can be won over, and nobody is ever lost. The design (§5, §8) promises more: neutrals that either side can sway, through envoys and through what happens to the things they care about, and faction leaders whose state drives their people. A king held by a traitor's counsel keeps his people out of the war, and a king set free brings them back. Design §8 calls swaying "a major source of different outcomes", and none of it exists in the engine yet. So no run can show the Ents roused or left sleeping, or Rohan slipping out of the war. Fate can't watch an Entmoot that might go either way. And the full default scenario can't have neutrals in it at all.

## Solution

Add faction leaders, dispositions that move during a run, and swaying by envoys and by events to the headless core. Prove them on a third slice scenario, **Rohan and the Ents**: 30 February to 7 March 3019, on a new map that joins the Westfold to the heart of Fangorn.

When this milestone is done:

- A faction's disposition can move during a run, and its side follows, with the gap between ±60 and ±30 (design §5). Everything that depends on side reads it fresh each day: armies and battles, encounters, captures, companies, captives and the ending rule.
- A faction can have a leader and a line of succession. Each day the leader pulls the faction's disposition toward the side they're in play for: an active leader toward their own, a corrupted one toward the side they switched to, and a dominated one toward their dominator's.
- A character can be **dominated**: subdued by a named character at the same place, as Théoden is by Gríma. A dominated character goes free when their dominator leaves them, or when an anchor frees them.
- An envoy travels to a faction's leader and argues each day in a persuasion contest. Each win moves the faction toward the envoy's side.
- A faction cares about certain places, and an army of one side harming them moves the faction away from that side.
- Anchors can shift a disposition and can depend on a faction's side.
- The Rohan and the Ents scenario plays a neutral Fangorn being argued with at the Entmoot while Saruman's tree-fellers go on cutting at its eaves. Meanwhile Théoden sits dominated by Gríma at Edoras until Gandalf comes, and Saruman's host marches on the Hornburg. If the Ents are won over, they march on Isengard and the Huorns come to Helm's Deep. If they aren't, Isengard stands and no forest comes to the Deeping-coomb.
- The viewer shows each faction's disposition, side and leader, shows who is dominated by whom, and marks changes of side and characters set free as turning points.

Helm's Deep and the road to Rivendell keep their scenarios, maps, golden runs and tuned shares, and must play exactly as before.

## User Stories

### Fate, the player

1. As Fate, I want to run Rohan and the Ents from the CLI and read a dated chronicle of the Entmoot, the healing at Edoras, the march on Isengard and the siege of the Hornburg, so that I can follow how the week went.
2. As Fate, I want the books' outcome to be the usual one but never certain: the Ents roused, Théoden freed, Isengard broken and the Hornburg held. Then a different week is always possible.
3. As Fate, I want to raise or lower the Ents' march, Gandalf's healing of Théoden and the host's march from Isengard with fate points, so that I can tip the week's turning points.
4. As Fate, I want my placements to visibly change how often Isengard is broken and how often the Hornburg falls, so that spending fate points matters.
5. As Fate, I want the chronicle to tell me when a faction changes side, when a dominated character goes free, and when a faction's leader is succeeded, so that the politics read as a story.
6. As Fate, I want the end of a run to say where each faction with a leader, or whose disposition moved, stood: its disposition, its side and who led it. Then I can see whether the Ents were won over and whether Rohan stayed in the war.
7. As Fate, watching in the viewer, I want to see each faction's disposition move day by day, with the thresholds marked, so that I can watch the Entmoot swing.
8. As Fate, watching in the viewer, I want to see that Théoden is dominated and by whom, so that I understand why Rohan isn't riding.

### Scenario author

9. As a scenario author, I want to mark a faction's disposition as fixed, so that Isengard and the Free Peoples can't be swayed in this slice.
10. As a scenario author, I want to name a faction's leader and a line of succession (Théoden, then Éomer), so that a faction is driven by its leader and goes on when the leader falls.
11. As a scenario author, I want to start a character dominated by another character at the same place, so that Théoden can start under Gríma's hold.
12. As a scenario author, I want a "sway a faction" goal, so that Gandalf can go to Rohan and Merry and Pippin can argue at the Entmoot.
13. As a scenario author, I want to give each faction a resistance to envoys, so that some peoples are harder to move than others.
14. As a scenario author, I want to list the places each faction cares about, so that Saruman's tree-fellers at Fangorn's eaves turn the Ents against him.
15. As a scenario author, I want to tune the leader's daily pull, an envoy's shift per win and the shift per day of harm in scenario data, as battle values already are, so that batch runs can settle them without code changes.
16. As a scenario author, I want an anchor effect that shifts a faction's disposition, so that an event can move a people at once.
17. As a scenario author, I want an anchor precondition on a faction's side, so that the Ents march only once Fangorn is on the good side, and the Huorns come only then.
18. As a scenario author, I want chronicle templates for a change of side, a domination ending and a leader's succession, in my own words, so that the engine stays free of Middle-earth text.
19. As a scenario author, I want clear load errors that name the bad field: an unknown leader, a leader or successor outside the faction, a dominator who isn't at the dominated character's place, a cared-about place not on the map, or a sway goal aimed at a fixed or unknown faction.
20. As a scenario author, I want the new map imported from ME-GIS by the existing tool, with travel days calibrated to Appendix B, so that it's built the same way as the first two.

### Tuner

21. As a tuner, I want the batch command to report, for each faction, how many runs it ended on each side and how many runs it changed side (with the first seed), and how many runs saw its leader succeeded, alongside the existing tallies. Then I can see what decides the Entmoot.
22. As a tuner, I want batch runs of Rohan and the Ents to be as fast as the other slices, 1,000 runs in under a minute.
23. As a tuner, I want every tuning choice recorded in a milestone document, as milestones 1 and 2 did.

### Developer and maintainer

24. As a developer, I want sides to keep the gap between joining at ±60 and falling back inside ±30, so that a faction doesn't flip-flop (design §5).
25. As a developer, I want everything that depends on side to read it fresh each day, so that a change of side takes effect everywhere at once with no stale copies.
26. As a developer, I want a corrupted character's side to be the side they switched to, recorded when they were corrupted, so that their faction later changing side doesn't change theirs.
27. As a developer, I want a side that gains its first character during a run to be able to fall from then on, so that the ending rule holds when sides change (design §10).
28. As a developer, I want every new draw (envoy contests) to go through the keyed random source with stable keys, and every loop to run in a fixed order, so that runs stay deterministic (ADR-0004).
29. As a developer, I want milestones 1 and 2's golden runs, target shares and speed checks to stay as they are, so that swaying breaks nothing that already worked.
30. As a developer, I want the engine to stay free of Middle-earth content (ADR-0005): Fangorn, Gríma and the Entmoot live only in data.
31. As a developer, I want the glossary to define the new terms (fixed, line of succession, dominated, dominator, resistance, cares, pull) and use them consistently.

## Implementation Decisions

These were settled in a grilling session on 1 December 2026, in which the user took the recommended answers.

### Scope and slice

- Milestone 3 is "faction leaders and swaying" (design §5, §8), proven on the **Rohan and the Ents** slice: from **30 February 3019**, when the Entmoot begins, to a date cap on **7 March 3019**.
  - Appendix B dates the slice: on 1 March Aragorn meets Gandalf. On 2 March Gandalf heals Théoden, the Rohirrim ride west, the second battle of the Fords of Isen is fought, the Entmoot ends, and the Ents march and reach Isengard that night. On 3 March the battle of the Hornburg begins and the Ents finish breaking Isengard.
- It's a **new scenario on a new map**. Helm's Deep keeps its own scenario, map, golden runs and tuned shares unchanged. Adding places to `westfold.json` would change how Helm's Deep's armies pick routes.
- **Not in this milestone**: a leader who gave up stalling their faction, despair from beliefs, swaying characters without a faction, helping (rather than harming) what a faction cares about, and the Ring's endgame (see Out of Scope).

### Dispositions and sides

- Each run keeps every faction's **disposition** and **side**. A faction starts on the side its disposition gives at ±60, and neutral otherwise.
  - During the run it joins a side when its disposition reaches +60 or −60, and falls back to neutral only when it comes inside ±30.
  - Dispositions are kept between −100 and +100.
- A faction can be marked **fixed** in scenario data. A fixed disposition never moves: not by its leader, envoys, events or anchors. An anchor's shift on a fixed faction is skipped and noted, like any effect that can't apply. Existing scenarios don't need the flag, because nothing in them moves a disposition.
- The run exposes each faction's disposition, side and leader.

### What a change of side does

A faction's side is read fresh each day wherever it matters, so a change made at the end of a day takes effect the next day.

- **Armies**: an army becomes hostile, or stops being hostile, to the other side's armies. A battle ends when one side has no army left at the place, through a change of side as through anything else. A capture goal on a place the army's own side now owns counts as holding it.
- **Companies**: members on opposite sides (good and evil) part ways, the newly opposed one leaving alone, as a corrupted character does. Neutrals may travel with either side.
- **Captives**: a captive whose captors are no longer of the side opposed to them walks free.
- **Places**: they go with their owner, since a place's owner is a faction.
- **The ending rule** counts the new sides at once. A side that gains its first character during a run can fall from then on, and a swayed faction can reopen a fallen side's last stand (design §10, ADR-0003).
- **A corrupted character** is on the side they switched to, recorded when they were corrupted. It's no longer worked out as the opposite of their faction's side, which can now change.
- **Beliefs** are kept as they are.
- **Who knows**: sides are open to see, like owners. ADR-0002's amendment gains sides. A change of side is a chronicle entry known to every faction.

### Faction leaders

- A faction may name a **leader** and a **line of succession** in scenario data. The leader and everyone in the line must belong to the faction.
- The leader changes only when they're killed or leave Middle-earth. The next character in line who is still in Middle-earth and alive takes over, with a chronicle entry. With no one left in line, the faction has no leader.
- A leader who is captured, dominated, corrupted or has given up stays the leader.
- **Pull**: each day the faction's disposition moves toward the side its leader pulls to, by a scenario rate (`sway.leaderPull`), stopping at ±100:
  - An active leader pulls toward their own side. So a faction that drifted comes back once its leader is free.
  - A dominated leader pulls toward their dominator's side.
  - A corrupted leader pulls toward the side they switched to.
  - A captured leader, a leader who gave up, a neutral leader and a faction with no leader pull nowhere.
- One consequence was accepted: a faction left long enough under a dominated leader crosses the thresholds. Rohan could leave the war, and in a long enough run join Isengard.

### Domination

- **Dominated** is a kind of subdued: held by a named character, the **dominator**, at the same place. It replaces design §5's use of "corrupted" for Théoden. A corrupted Théoden would switch side and ride off to serve Isengard.
- A dominated character:
  - doesn't act, can't lead an army, and doesn't count for the ending rule, like any subdued character
  - stays where they are, leaving their company if it moves on
  - makes no escape contest
  - goes free (back to active) at the end of a day when their dominator isn't at the same place, for any reason (fled, killed, taken away), or when an anchor's change-state effect makes them active
  - gets a chronicle entry when freed, known to their faction and their dominator's
- Only domination drags a faction: a dominated leader pulls toward their dominator's side, while a captured leader pulls nowhere.
- A scenario can start a character dominated, naming the dominator. It's a load error if the dominator isn't at the same place, or if the dominator is on the dominated character's own side.

### Envoys

- The goal vocabulary gains **sway a faction** (design §7). A character with it makes for wherever that faction's leader is, scored like a goal to reach that place. A faction with no leader, or a fixed one, can't be reached by envoys, and the goal scores nothing.
- Each day an active envoy is at the place where the faction's leader is, they make one **persuasion contest**:
  - against the best persuasion among active characters there who are on the side opposed to the envoy (Gandalf against Gríma at Edoras)
  - or, with no such rival there, against the faction's **resistance** from scenario data
- A win moves the faction toward the envoy's side by `sway.envoyShift`. A neutral envoy pulls nowhere and makes no contest.
- Contests use the scenario's contest curve and the keyed random source. They aren't chronicle entries of their own: what shows is the change of side they lead to. The viewer shows the disposition moving.

### Events

- A faction may list the **places it cares about** (its land, its forests).
- At the end of each day, for each place a faction cares about, each side that has an army standing there, fighting there or capturing it that day moves the faction away from that side by `sway.harmShift`. That's once per side per place per day.
- This applies to every faction that isn't fixed. Only harm counts for now: helping comes later.

### Anchors

- New effect: **shift a disposition** (a faction and an amount, either way), skipped and noted for a fixed faction.
- New precondition: **a faction is on a side** (good, evil or neutral).
- The existing change-state effect to active frees a dominated character, as it already frees a captive.

### Chronicle

- New templates: a faction changes side (joins good, joins evil, falls back to neutral), a dominated character goes free, and a faction's leader is succeeded. They have slots for faction, side, character, place and date.
- Knowledge: a change of side and a succession are known to every faction. A freeing is known to the freed character's faction and their dominator's.
- Envoy contests and harm aren't entries. All templates are in the scenario's own words (design §13).

### Batch report and CLI

- The batch report gains a **sides** tally. For each faction, it gives how many runs ended with it good, neutral and evil, and how many runs saw it change side, with the first seed. It also gives how many runs saw each faction's leader succeeded. The existing tallies are unchanged.
- The `run` command closes, after the army lines, with one line per faction that has a leader or whose disposition moved: its disposition, side and leader. With `--faction`, only that faction's own line. Milestones 1 and 2's output stays byte-identical, because no faction in them has a leader or moves.

### Run snapshot and viewer

- The run snapshot gains each faction's disposition and leader, and each subdued character's dominator where they're dominated. The tick-1 snapshot goldens are regenerated for the new fields, and nothing else in them may change.
- The viewer:
  - adds Rohan and the Ents to its scenario list
  - shows a faction panel with each faction's disposition on a bar marked at ±30 and ±60, its side and its leader
  - shows "dominated by Gríma" on a dominated character's card and in the cast list
  - treats a change of side, a domination ending and a succession as turning points, with cards over the map
- The map colours that already follow side follow it as it changes.

### Map and scenario data

- **Map**: a new import recipe and map, **Fangorn and the Westfold** (`data/maps/fangorn-and-the-westfold*.json`), built by the existing import tool from ME-GIS.
  - It repeats the Westfold's nine places, routes and dated journeys, with the same ids, so the Helm's Deep anchors carry over.
  - It adds **Derndingle** (in the ME-GIS place layer) and **the western eaves of Fangorn**, added by hand on the way from Derndingle to Isengard.
  - The Westfold's own recipe and map are unchanged.
  - Travel days are calibrated to Appendix B: the Ents march from Derndingle on 2 March and reach Isengard that night. Éomer's ride from the edge of Fangorn to Edoras is only checked to arrive by 1 March.
  - Gríma's flight to Isengard (2 to 5 March) isn't calibrated. The books give no reason he took three days.
- **Factions**:
  - Rohan: good at +80, led by Théoden, then Éomer; resistance 5; cares about its Westfold places.
  - Isengard: fixed at −100, led by Saruman.
  - Free Peoples: fixed at +100, no leader.
  - Fangorn: neutral at about +40, led by Treebeard; resistance 6; cares about the edge of Fangorn, Derndingle and the western eaves.
  - Saruman's felling of Fangorn's trees before the run is carried by Fangorn's starting disposition.
- **Cast on 30 February**:
  - Treebeard, Merry and Pippin are at Derndingle. The hobbits' goal is to sway Fangorn.
  - Gandalf waits at the edge of Fangorn.
  - Aragorn, Legolas and Gimli are at the edge of Fangorn, having met Éomer on the plains that day.
  - Éomer is at the edge of Fangorn, riding home to Edoras.
  - Théoden is at Edoras, dominated by Gríma, with Háma. Gríma's goal is to sway Rohan.
  - Gamling is in the Hornburg, Erkenbrand at the Fords of Isen, and Saruman in Isengard.
- **Armies at the start**:
  - Saruman's Uruk-hai and Dunlendings in Isengard, holding it until the host marches.
  - Isengard's garrison.
  - Saruman's tree-fellers, a small Isengard army at the western eaves of Fangorn.
  - The Hornburg's garrison under Gamling, and Erkenbrand's Westfold riders at the Fords.
  - Théoden's éoreds appear when Théoden is freed. The Ents and the Huorns appear by anchors.
  - Strengths start from Helm's Deep's. The Ents' strength stands for their might, not their number.
- **Candidate anchors**, each a book event with preconditions and a base probability. The user reviews the final list and probabilities, as with milestones 1 and 2.
  - Aragorn, Legolas and Gimli meet Gandalf in the eaves of Fangorn (1 March). Gandalf's goal becomes swaying Rohan.
  - Éomer is arrested at Gríma's word on his return to Edoras.
  - Gandalf heals Théoden at Edoras (2 March). Théoden and Éomer go free, Gríma flees for Isengard, and the éoreds ride with Théoden.
  - Saruman's host marches from Isengard (2 March).
  - The Ents march on Isengard: Fangorn is on the good side, from 2 March. This adds the Ents' army at Derndingle, led by Treebeard, to capture Isengard.
  - Helm's Deep's six anchors, with the Huorns gathering now also needing Fangorn on the good side.
  - Possibly a non-canonical near-zero anchor that uses the shift-disposition effect, for Fate to raise.
- **End conditions**:
  - the Hornburg owned by Isengard (it falls)
  - Isengard's armies broken: the host, the garrison and the tree-fellers all gone (the canonical end)
  - the date cap on 7 March 3019
- **Fate**: 12 points at 1 per 10 percentage points, as in the other slices.

### Targets

Over seeds 1–1,000 and again over 1,001–2,000, with no fate placements:

- Isengard's armies broken, the canonical end, in 45–65% of runs, and the most common ending.
- The Hornburg falls in 15–35%.
- Time runs out in at most 30%.
- Fangorn ends on the good side in 65–85%.
- Rohan ends on the good side in at least 90%.
- Fate visibly moves outcomes: lowering the Ents' march by 50 points lowers the canonical share by at least 15 points, and lowering the healing of Théoden by 50 points raises the Hornburg falling by at least 10 points.

These come from the user's acceptance of the recommendations. The user can still revise them before tuning starts.

### Docs

- **Glossary**: fixed, line of succession, dominated, dominator, resistance, cares and pull, each with an _Avoid_ list. Leader, sway, envoy and disposition already exist and get sharpened.
- **Design**:
  - §5: the hysteresis is real now; leaders' pull; domination as a kind of subdued, replacing "corrupted" for Théoden; a corrupted character's side is recorded.
  - §8: envoy contests and harm to places cared about.
  - §10: a side gaining its first character.
  - §14: the milestone 3 slice.
  - §16: the starting values of the leader's pull, envoy shift, harm shift and resistance.
  - §17: stall and despair from beliefs deferred.
- **ADR-0002's amendment** gains sides as open to see.

## Testing Decisions

- **One seam: the run.** Every behaviour is tested by loading a scenario from JSON, starting a run with a seed (and fate placements where relevant), simulating ticks or completing it, and asserting on what the run exposes: dispositions, sides, leaders, character states and dominators, armies, battles, companies and chronicle entries. There is no separate unit seam for a contest or a pull.
- **Good tests check external behaviour only.** Where a rule is probabilistic, tests choose ratings and resistances extreme enough that the outcome holds over a range of seeds, or assert shares over a batch with wide margins.
- **Synthetic scenarios** test the rules. A sway scenario helper, alongside `ArmyScenario` and `EncounterScenario`, builds small scenarios on the test travel map with a good, an evil and a neutral faction, leaders, envoys, cared-about places and armies. Tests cover:
  - the thresholds and their gap
  - fixed dispositions
  - every consequence of a change of side
  - a corrupted character's recorded side
  - succession
  - each kind of pull
  - domination and its ending
  - envoy contests with and without a rival
  - harm to places cared about
  - the new effect and precondition
  - the ending rule with a side gained mid-run
- **Scenario file tests** check that valid leader, domination, sway and care data loads, and that each kind of bad data fails with an error naming the field.
- **Milestone tests** check the Rohan and the Ents scenario as the other slices are checked:
  - a golden run, and another with fate placements
  - per-anchor tests
  - a cast test
  - an anchor review list
  - target shares on two seed ranges
  - Fate moving outcomes
  - a batch speed check
- **CLI tests** check the closing faction lines and the sides tally.
- **Map import tests** check the new recipe against its calibration, skipping when the ME-GIS layers are absent.
- **Browser**: the shared `golden-runs.json` gains the new scenario's golden runs, so the WebAssembly check covers it. The viewer's own logic, such as the disposition bar's thresholds, gets `node --test` tests where it's more than markup.
- **Regression**: every existing test passes, including milestones 1 and 2's golden runs, target shares and speed checks. The one exception is the tick-1 snapshot goldens, regenerated for the new fields only. A scenario with no leaders, envoys, cares or shift effects must behave exactly as today.
- **Build checks**: the determinism bans and `EngineContentTests` keep passing.

## Out of Scope

- A leader who gave up stalling their faction, and hope draining from beliefs into despair (ADR-0002). Nothing in this slice makes a character give up without an anchor. Both come with the milestone that brings Denethor.
- Swaying characters without a faction (Beorn, Gollum). No character in this slice is factionless.
- Helping what a faction cares about, and caring about characters rather than places.
- A disposition fixed only while a named leader leads (Isengard while Saruman leads it). Fixed is a plain flag for now.
- Dunland as a faction of its own. The Dunlendings stay an Isengard army.
- The Ring's endgame: destruction at one place, the bound effect and the returned-to-maker effect. That's milestone 4.
- How fast news travels inside a faction, supply and attrition, and wounds.
- Merging the slices' maps into one full map.
- LLM narration and scored challenges.

## Further Notes

- This follows milestone 2's shape. The core is built test-first, the scenario is drafted from the books and reviewed by the user, and the milestone closes on tuning with every exit check automated (design §15).
- **The Entmoot should be a real question.** Fangorn's starting disposition, its resistance, the hobbits' persuasion, the envoy shift and the tree-fellers' harm should together make the Ents cross +60 around 1 or 2 March in most runs, but not all. If either source of sway alone settles it, Fate's lever on the Ents' march is all that's left to decide it.
- **Within this slice, the leader's pull barely shows.** Théoden is freed on 2 March in most runs, three days in. It matters in runs where Gandalf doesn't come, and in the full scenario, where Gríma's hold lasts years. Tune it so Rohan stays on the good side in nearly every run here, rather than to make the slice dramatic.
- Milestone 2's lessons carry over:
  - Give every army one place goal, or it oscillates between two nearby ones.
  - The battle rules break a large host slowly, so the canonical end leans on the Huorn anchors as in Helm's Deep.
  - The Ents must be strong enough to take a fortified Isengard in a day or two, so their strength is a tuning value, not a headcount.
- The code review at the end should check the spec against ADR-0002 (decisions on beliefs; sides open to see), ADR-0003 (neutrals swayable; the ending rule), ADR-0004 (determinism) and ADR-0005 (no Middle-earth in the engine).

## Decided during implementation

Where building the milestone settled something this spec left open, or chose differently from it. Each points to where it's recorded.

- **Changes of side** have three templates, `joinsGood`, `joinsEvil` and `fallsBackToNeutral`, not one with a `{side}` slot, so each wording stays the scenario's own (ticket 01). Side changes and successions have no `{place}` slot, since neither happens at a place; a domination ending may name the freed character's place (code review).
- **`rewriteArmyGoals`** is a new anchor effect, so an order can send a holding army out to march, as Saruman's host is (ticket 11).
- **Envoys and rivals** are those who act, corrupted characters included, for the side they switched to (ticket 06).
- **Envoys see where a leader truly is**, or where a leader on a route is making for: ADR-0002's second amendment (ticket 06).
- **Harm** comes only from a side the faction isn't on, and neutral armies harm no one, so a faction's own armies in its land harm nothing (ticket 07, design §8).
- **One sway phase** at the end of the day, after the successions and before the end conditions, in the order harm, envoys, pull (tickets 04, 06 and 07, design §8).
- **An active leader** pulls toward the side their faction started on, so a faction swayed off it comes back once its leader is free; a faction that started neutral is pulled toward the side it's on now (code review, design §5).
- **A dominator holds** only while they act at the dominated character's place, so a dominator who is subdued or has given up frees them (ticket 05, design §5).
- **Merry and Pippin** follow the Ents to Isengard a day later, rather than riding in Treebeard's company into the battle (ticket 11, [m3-anchors.md](../../docs/m3-anchors.md)).
- **Saruman stays** in Isengard, active, when it's broken, rather than being taken by the Ents (ticket 11, m3-anchors.md).
- **The breaking of Isengard** removes the tree-fellers too, since the Ents pass them on the march without a battle (ticket 11, m3-anchors.md).
- **Gandalf seeks Erkenbrand** only once he has healed Théoden, since there's no ride west without the healing (ticket 11, m3-anchors.md).
- **The éoreds' goal** has a weight of 4, not Helm's Deep's 1, or their caution keeps them at Edoras (ticket 11, m3-anchors.md).
- **The tuned sway values** are a leader's pull of 2, an envoy shift of 15, a harm shift of 2, and Fangorn at +42 with resistance 9. The Entmoot decides by 2 March in under half the runs, fewer than the further note hoped, since that can't be had with Fangorn good in 65–85% when sway only adds up (ticket 14, [m3-tuning.md](../../docs/m3-tuning.md)).
- **The map import tool** gained `crossCountry` for a place added along a way off the roads, and `uncalibrated` for a dated journey that sets and checks nothing, as Gríma's flight (ticket 09).
