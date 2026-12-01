# Milestone 2: Helm's Deep (armies and battles)

**Status:** ready-for-agent

## Problem Statement

Milestone 1 plays the road to Rivendell well, but only with small companies of named characters. The War of the Ring is also fought by hosts. The design (§5, §9, §14) promises armies, places that are owned, fortified and garrisoned, battles fought one round a day, and sieges, and none of these exist in the engine yet. So no run can show a war being fought: no fortress holds or falls, a battle can't kill or capture a leader, and Fate can't watch a siege go either way. Until the engine has armies and battles, the full default scenario can't grow beyond the Ring's journey, and the viewer has nothing worth watching.

## Solution

Add armies, battles and sieges to the headless core, and prove them on a second slice scenario: **Helm's Deep**, 2 to about 6 March 3019 on a new Westfold map.

When this milestone is done:

- A scenario can give places an owner and fortifications, and can field armies with a faction, strength, morale, march pace, goals and an optional leader.
- Armies march along routes and decide where to go on their faction's beliefs. Hostile armies at the same place fight one round a day, and a battle at a fortified place becomes a siege. Morale breaks, and broken armies retreat or rout. Places change owner.
- Characters present add their leadership to a battle and risk being killed or taken.
- Anchors can add and remove armies, and can depend on battles and on who owns a place.
- The Helm's Deep scenario plays Isengard's host against the Rohirrim at the Fords of Isen, the Westfold and the Hornburg. Théoden, Aragorn, Legolas, Gimli, Éomer, Erkenbrand and Gandalf are in it. The Huorns, and Gandalf and Erkenbrand arriving at dawn, are anchors.
- The scenario ends when the Hornburg holds (Isengard's host is broken), when the Hornburg falls, when time runs out, or under the ending rule.
- Batch runs show that the canonical outcome, the Hornburg holding, is the most common one but not certain, and that Fate's placements move it.

Milestone 1's scenario has no armies and must play exactly as before: its golden runs and target shares do not move.

## User Stories

### Fate, the player

1. As Fate, I want to run the Helm's Deep scenario from the CLI and read a dated chronicle of the march, the battles and the siege, so that I can follow how the war in the Westfold went.
2. As Fate, I want the Hornburg to hold in most runs but not all, so that the books' outcome is the usual one and a different war is always possible.
3. As Fate, I want to raise or lower the Huorns' anchor with fate points, so that I can make it more or less likely that Isengard's host is caught at the valley mouth.
4. As Fate, I want to raise or lower the dawn arrival of Gandalf and Erkenbrand, so that I can decide whether help comes to the Hornburg.
5. As Fate, I want my placements to visibly change how often the Hornburg falls, so that spending fate points matters.
6. As Fate, I want to see in the chronicle when a battle begins, when an army's morale breaks, when it retreats or routs, and when a place changes owner, so that the course of a battle reads as a story.
7. As Fate, I want to see when a named character falls or is taken in battle, so that losses among the leaders are visible.
8. As Fate, I want the chronicle seen from one faction (`--faction`) to show only what that faction knows about the armies, so that I can follow Isengard's or Rohan's picture of the war.
9. As Fate, I want each army's strength and morale reported at the end of a run, so that I can see how the battle stood when it ended.
10. As Fate, I want the run's ending to say why it ended (the Hornburg held, it fell, time ran out, or a side fell), so that I know the outcome at a glance.

### Scenario author

11. As a scenario author, I want to give each place an owner faction and a fortifications value, so that a fortress can be stronger to defend than an open field.
12. As a scenario author, I want to declare armies with an id, name, faction, strength, morale, starting place and march pace, so that a scenario can field hosts.
13. As a scenario author, I want to give an army an optional leader character, so that a named leader can drive it and be at risk with it.
14. As a scenario author, I want to give armies weighted goals from the design's vocabulary (reach a place, hold a place, capture a place, protect a place), so that armies pursue the aims they had in the books.
15. As a scenario author, I want characters and companies to be able to hold, capture or protect a place too, so that the goal vocabulary is the same for everyone.
16. As a scenario author, I want to tune battle values (casualty rate, fortifications bonus, leadership bonus, morale loss per casualty, break and rout thresholds, noise, and character risk) in scenario data, as contest steepness already is, so that batch runs can settle them without code changes.
17. As a scenario author, I want an anchor effect that adds an army at a place, so that the Huorns or Erkenbrand's riders can arrive when the story calls for them.
18. As a scenario author, I want an anchor effect that removes an army, so that a host can be lost the way Isengard's was in the Huorns' forest.
19. As a scenario author, I want an anchor effect that adjusts an army's strength or morale, so that an event can hearten or shake a host.
20. As a scenario author, I want anchor preconditions on a battle being fought at a place, so that an anchor can roll only while the Hornburg is under siege.
21. As a scenario author, I want anchor preconditions on who owns a place, so that an anchor can depend on a place having fallen or held.
22. As a scenario author, I want anchor preconditions on an army being at a place, so that an anchor can depend on where a host has marched.
23. As a scenario author, I want an end condition for a place being owned by a faction, so that the Hornburg falling can end the slice.
24. As a scenario author, I want an end condition for all of a faction's armies being broken (routed or destroyed), so that the Hornburg holding can end the slice.
25. As a scenario author, I want chronicle templates for every new kind of event, written in my own words, so that the battle story is told in the scenario's voice and the engine stays free of Middle-earth text.
26. As a scenario author, I want clear load errors that name the bad field when army, place or battle data is wrong (an unknown faction, a leader who doesn't exist, a negative strength, morale out of range), so that mistakes in the data are quick to fix.
27. As a scenario author, I want the Westfold map imported from ME-GIS by the existing import tool, with travel days calibrated to Appendix B, so that the second map is built the same way as the first and its coordinates stay out of git.

### Tuner

28. As a tuner, I want the batch command to report how often each place changed owner and how often each army was broken, alongside endings and anchor frequencies, so that I can see what decides the battle.
29. As a tuner, I want batch runs of Helm's Deep to be as fast as milestone 1's, 1,000 runs in under a minute, so that tuning stays practical.
30. As a tuner, I want target shares agreed with the user before tuning, so that I tune towards an agreed feel rather than my own guess.
31. As a tuner, I want every tuning choice and what was tried recorded in a milestone document, as milestone 1 did, so that the reasons behind the numbers survive.

### Developer and maintainer

32. As a developer, I want hostile armies at the same place to fight one round a day, with casualties from strength modified by fortifications, leaders and morale, plus seeded noise, so that battles follow design §9.
33. As a developer, I want a battle at a fortified place to be a siege that lasts several days because the defenders are harder to hurt, so that sieges come from the same rule rather than special code.
34. As a developer, I want an army whose morale breaks to retreat along a route to a place without hostile armies, preferring one its side owns, and to rout when there is no such route or its morale collapses, so that battles end the way design §9 describes.
35. As a developer, I want a place to change owner when, at the end of a tick, armies of the other side are there and none of its owner's side remain, so that captures follow from battles.
36. As a developer, I want active characters at a battle on an army's side to add their leadership and to make a daily risk contest, being killed or subdued on losing, so that battles put leaders at risk like encounters do.
37. As a developer, I want companies of a side with no army at a place where a hostile army stands to risk being overrun, so that characters can't shelter beside an enemy host for free.
38. As a developer, I want an army's leader to march with the army, and an army whose leader is killed, subdued or gives up to lose morale and go on leaderless, so that leaders matter and their loss shows.
39. As a developer, I want armies to decide where to march with the same utility approach as companies, scoring their goals against their faction's beliefs, including what the faction believes about hostile armies, so that ADR-0002 holds for armies too.
40. As a developer, I want factions to gain sightings of hostile armies through detection within reach, with armies far easier to see than companies, so that armies act on beliefs and not on the true state of the world.
41. As a developer, I want armies to be ignored by the ending rule, so that ADR-0003 holds: only named characters on a side count.
42. As a developer, I want every army and battle draw to go through the keyed random source with stable entity keys, and every loop to run in a fixed order, so that a run stays a pure function of scenario, seed, fate placements and engine version.
43. As a developer, I want milestone 1's golden runs, target shares and speed check to stay exactly as they are, so that adding armies breaks nothing that already worked.
44. As a developer, I want a golden-run test that pins Helm's Deep's chronicle for a fixed seed, so that any change in battle behaviour shows up.
45. As a developer, I want every exit check of milestone 2 to be an automated test, so that the milestone closes the same way milestone 1 did (design §15).
46. As a developer, I want the engine to stay free of Middle-earth content, so that ADR-0005 holds: the Westfold, Isengard and the Huorns live only in data.
47. As a developer, I want the glossary to define the new terms (strength, morale, fortifications, owner, garrison, retreat, rout, march pace) and use them consistently, so that code, tests and docs speak one language.

## Implementation Decisions

### Scope and slice

- Milestone 2 is "armies and battles" (design §14), proven on the **Helm's Deep** slice: from 2 March 3019, when Théoden rides west from Edoras, to about 6 March 3019. The exact start and end dates, and every dated stop, come from Appendix B and the story, verified when the scenario is drafted.
- Swaying, faction leaders who drive their faction's disposition, and the Ring are not part of this slice. Rohan starts on the good side and Isengard on the evil side, both with fixed dispositions. The Dunlendings fight as part of Isengard's armies rather than as a swayable faction.

### World model additions

- **Place**: gains an optional **owner** (a faction) and **fortifications** (a number, 0 for an open place). These live in the scenario, not the shared map: the map stays places, routes, terrain, danger and travel days (design §13), and different scenarios can start with different owners. A place's **garrison** is the armies of its owner's side that are at the place. It isn't a separate field.
- **Army**: a body of nameless troops with an id, a name, a faction, **strength** (a whole number of troops), **morale** (0–100, like pools), a place, a **march pace** (a multiplier on route travel days, so riders march faster than infantry), weighted goals and an optional **leader** character. Armies never count towards the ending (ADR-0003).
- An army's leader marches with the army rather than in a company, and is at the army's place. If the leader is killed, subdued or gives up, the army loses a scenario-set amount of morale and goes on leaderless. A character may lead at most one army.
- The run exposes armies (id, faction, strength, morale, place or route, leader) and place owners, in the same way it already exposes companies and character states.

### Goals

- The goal vocabulary gains **hold a place**, **capture a place** and **protect a place** (design §7). Armies, characters and companies can all hold them. "Protect a character" stays out of scope.
- Armies choose where to march with the same utility approach as company decisions: score each reachable destination against the army's weighted goals and its faction's beliefs. That includes believed hostile armies, whose strength an outnumbered army weighs as danger, so a weaker army tends to fall back on fortifications. A holding army stays put unless its goals outweigh holding.

### Beliefs about armies

- Factions keep beliefs about hostile armies: a last-known place, a strength estimate and an age, as they already do for characters.
- Armies are seen through the existing detection rule, at the scenario's detection reach. They're much easier to see than companies: a scenario-set detection bonus against armies, so in practice a host within reach is always seen. The searching side can be a company or an army. A sighting of an army is a chronicle entry known to the sighting faction.

### Battles

- Hostile armies (of opposite sides) at the same place at the end of movement fight one **round** a day. Battles happen only at places. Armies don't fight on routes, and they pass each other on a route without fighting (a deliberate simplification).
- Each round, each side's casualties come from the other side's effective strength times a scenario-set casualty rate, with seeded noise. Effective strength is strength scaled by morale and by the best leadership among the side's leaders and active characters present. The defenders (armies of the place owner's side) have their casualties divided by a factor that grows with the place's fortifications.
- Casualties reduce strength and cost morale in proportion to the share of strength lost.
- When an army's morale falls below the **break** threshold, it **retreats** along a route to an adjacent place with no hostile armies, preferring one its side owns. With no such route, or with morale below the **rout** threshold, it **routs**: it's removed from the run with a chronicle entry. An army reduced to zero strength is destroyed.
- A **siege** is a battle at a place with fortifications above zero. It isn't a separate mechanism. It lasts several days because fortifications slow the defenders' losses. The chronicle names it a siege when the battle starts at a fortified place.
- **Capture**: at the end of a tick, a place whose owner's side has no army there, and where an army of the other side stands, changes owner to that army's faction. A place with no owner is captured the same way by the first army of either side to hold it alone.
- **Characters in battle**: active characters at a battle whose side has an army there add their leadership. Each makes a daily risk contest of their prowess against a scenario-set battle danger, scaled by the enemy's strength advantage. *Approved addition (ticket 16; the user kept it on 1 December 2026, after the code review):* the walls shelter the garrison's characters as they shelter its armies, so for characters of the place owner's side the battle danger is divided by the same factor as the garrison's casualties. Besiegers, and companies overrun with no army of their side at the place, get no shelter. Losing it, a second contest decides between subdued (taken by the enemy army's leader's side, travelling with that army's leader or remaining at the place as a captive) and killed, mirroring encounters (design §9). A character faces at most one battle risk contest a day, and a character in a battle that day takes part in no encounter.
- **Overrun**: a company of a side that has no army at a place where a hostile army stands is overrun. Each active member makes the battle risk contest as above, unless the company slips away first through a stealth contest against the army's detection.
- All battle numbers (casualty rate, fortifications factor, leadership bonus, morale loss per casualty share, break and rout thresholds, noise, leaderless morale loss, battle danger, army detection bonus) are scenario data under a `battles` section, like `contests.steepness`. Design §16 gets the starting values.

### Anchors

- New effects: **add an army** (a full army definition at a place), **remove an army**, and **adjust an army's** strength or morale. As now, an effect that can't apply (an army already gone) is skipped and noted in the chronicle.
- New preconditions: **a battle is being fought at a place**, **a place is owned by a faction (or by a side)**, and **an army is at a place**.

### End conditions

- **Place owned by** (a place and a faction or side): ends the run when the place's owner matches.
- **Armies broken** (a faction): ends the run when the faction has fielded armies and none remain.
- These add to the ending rule and never replace it. Each tick checks end conditions first, then last stands, then the stall rule (design §10).

### Chronicle

- New templates: battle begins, siege begins, an army retreats, an army routs, an army is destroyed, a place changes owner, an army is sighted, an army arrives (added by an anchor), and a character killed or taken in battle. Templates have slots for armies, places, factions, characters and dates.
- The chronicle doesn't get an entry for every daily round. Instead, the battle-ends entry (when one side breaks, routs or is destroyed) carries the battle's length in days and both sides' losses.
- Knowledge: a battle entry is known to every faction with an army or an active character at the place. A sighting is known to the sighting faction. A change of owner is known to the old and new owners.
- All templates are in the scenario's own words. Text from the books is never quoted (design §13).

### Batch report and CLI

- The batch report gains **place captures** (how many runs saw each place change owner, with the first seed) and **armies broken** (how many runs saw each army retreat, rout or be destroyed). The existing ending and anchor tallies are unchanged.
- The `run` command prints the chronicle as now, followed by a closing line per army with strength, morale and place. `batch` prints the new tallies. Fate placements and `--faction` work unchanged.

### Map and scenario data

- A new import recipe and map, **the Westfold**, is built by the existing map import tool from ME-GIS. It has roughly 10–15 places, among them Edoras, the Fords of Isen, Isengard, the edge of Fangorn, Helm's Dike, Helm's Deep (the Deeping Wall) and the Hornburg. Places missing from ME-GIS are added by hand, as milestone 1 did.
- Travel days are calibrated to dated journeys in Appendix B and the story: Théoden's ride from Edoras to Helm's Deep, and Isengard's host from Isengard by the Fords of Isen. Positions stay in the git-ignored positions folder.
- The scenario's cast: Théoden, Éomer, Aragorn, Legolas, Gimli, Gamling, Háma, Erkenbrand, Gandalf and Saruman. Armies: Isengard's host (Uruk-hai and Dunlendings, possibly as more than one army), Rohan's éoreds with Théoden, the Hornburg's garrison, and Erkenbrand's Westfold riders.
- Candidate anchors, each a book event with preconditions and a base probability, as in milestone 1:
  - the second battle of the Fords of Isen scattering the Westfold's defenders
  - Gandalf leaving the king's company to seek Erkenbrand
  - the Huorns gathering at the mouth of the Deeping-coomb
  - Gandalf and Erkenbrand arriving at dawn
  - the Huorns swallowing the broken host
  - possibly a non-canonical anchor with a near-zero base probability, such as Isengard breaching the Hornburg's gate, for Fate to raise

  The user reviews the final anchor list and its probabilities (design §13), as milestone 1's anchor review list did.
- End conditions:
  - the Hornburg owned by Isengard (it falls)
  - Isengard's armies broken (the Hornburg holds)
  - a date cap

### Docs

- The glossary gains the new terms with _Avoid_ lists: strength, morale, fortifications, owner, garrison, retreat, rout and march pace. Army, battle, round and siege already exist.
- Design §14 records the Helm's Deep slice, and §16 the battle starting values.
- An ADR is warranted for battles being fought only at places, with armies passing on routes, if the implementation confirms that choice.

## Testing Decisions

- **One seam: the run.** Every behaviour is tested by loading a scenario from JSON, starting a run with a seed (and fate placements where relevant), simulating ticks or completing it, and asserting on what the run exposes: armies, place owners, character states, state changes, companies, faction beliefs and chronicle entries. There is no separate unit seam for a battle round.
- **Good tests check external behaviour only**: outcomes, chronicle text and what each faction knows. They never check internal helpers or formulas. Where a rule is probabilistic, tests choose ratings and strengths extreme enough that the outcome holds over a range of seeds (as `EncounterTests` does across seeds 1–20), or assert shares over a batch with wide margins.
- **Synthetic scenarios** test the rules. A battle scenario helper, alongside `EncounterScenario`, `HuntScenario` and `EffectScenario`, builds small scenarios on the test travel map with two hostile factions, configurable armies, owners, fortifications and characters. Tests cover:
  - battles and sieges
  - morale breaks, retreats and routs
  - captures
  - characters' leadership and risk
  - overruns
  - leaderless armies
  - army decisions and army sightings
  - each new anchor effect and precondition
  - each new end condition
  - the ending rule ignoring armies
- **Scenario file tests** check that loading valid army, place and battle data works and that each kind of bad data fails with an error naming the field, as the existing file tests do (`EndingRuleFileTests`, `ItemFileTests`, `AnchorEffectDataTests` and the like).
- **Milestone tests** check the Helm's Deep scenario, as milestone 1's golden-run folder does:
  - a golden-run test pinning one seed's chronicle, and another with fate placements (prior art: `RoadToRivendellTests`, `FateGoldenRunTests`)
  - per-anchor tests (prior art: `WeathertopTests`, `FordOfBruinenTests`)
  - a cast test
  - an anchor review list test
  - target shares over two seed ranges (prior art: `MilestoneTargetTests`)
  - fate visibly moving outcomes
  - a batch speed check of 1,000 runs in under a minute (prior art: `BatchSpeedTests`)
- **CLI tests** check the closing army lines and the new batch tallies through the command entry point, as `RunCommandTests` and `BatchCommandTests` do.
- **Map import tests** check the Westfold recipe against the calibration, as `CalibrationTests` and `MilestoneMapTests` do. Tests that need the ME-GIS layers skip when the layers are absent, as now.
- **Regression**: every existing test, including milestone 1's golden runs and target shares, passes unchanged. A scenario with no armies must behave exactly as it does today.
- **Build checks**: the determinism bans and `EngineContentTests` (no Middle-earth content in the engine) keep passing.

## Out of Scope

- Swaying neutrals: envoys, events and disposition shifts (design §8). Rohan and Isengard have fixed sides in this slice.
- Faction leaders driving their faction's disposition or conduct, such as Théoden under Saruman. The slice starts after Théoden is freed.
- The Ring and its item effects in battle: the **bound** effect's morale collapse and the **returned to maker** effect's boost to armies. They need armies, but no scenario exercises them yet.
- Wounds as a character condition. Design §9 mentions characters being wounded in battle, but there is no wounded state, so battle risk ends in killed or subdued only.
- Battles on routes, and armies blocking routes.
- Supply and attrition (design §17).
- The "protect a character" goal.
- The Ents' assault on Isengard as a battle. It can appear as an anchor effect if the scenario needs it, but Isengard's fall isn't modelled as a siege.
- The viewer, LLM narration and scored challenges.
- Merging the Westfold map with the road to Rivendell into one full map.

## Further Notes

- This follows milestone 1's shape: the core is built test-first, the scenario is drafted from the books and reviewed by the user, and the milestone closes on tuning against agreed targets with every exit check automated (design §15). As in milestone 1, ticket 20, the target shares must be agreed with the user before tuning starts. A reasonable starting proposal is the Hornburg holding in 60–75% of runs and falling in 20–35%, with time running out in at most 15%.
- Milestone 1's tuning notes found that losses were decided by how often riders found the company, not by the anchors. Battles should be tuned so that the anchors (the Huorns and the dawn arrival) visibly matter, or Fate will have little to do in this slice.
- Battle numbers and army strengths should start from the books where they give them (Isengard's host is described as numbering in the thousands, and the Hornburg's defenders as far fewer) and then be settled by batch runs.
- The two-axis code review at the end should check the spec against ADR-0002 (armies decide on beliefs), ADR-0003 (armies never count towards the ending), ADR-0004 (determinism) and ADR-0005 (no Middle-earth in the engine).
