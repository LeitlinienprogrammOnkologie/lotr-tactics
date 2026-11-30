# 12: Character states and encounters

**What to build:** Each character has one of the five states: active, corrupted, subdued, gave up or killed (design §5). Sides come from faction dispositions, which are fixed in this milestone. When companies on opposite sides meet and detection succeeds, contests resolve an encounter: the quarry escapes, or characters are subdued or killed. Subdued characters can escape later. Only active characters act.

**Blocked by:** 10

**Status:** done

- [x] The five states exist, with the reversibility shown in the design's table. This ticket exercises active, subdued and killed.
- [x] Prowess contests decide an encounter, with leadership as a bonus, and each character escapes, is subdued or is killed.
- [x] Subdued and killed characters leave their company, and a company with no active members stops acting. A subdued character gets a daily escape contest of stealth against their captors.
- [x] The chronicle has entries for encounters, changes of state and escapes, each tagged with which factions know about it.
- [x] Tests cover each outcome and show that the same seed reproduces it.

## Comments

**Done (agent):**

- Data: a faction takes `"disposition"` (-100 to 100, default 0), and a factionless character can carry their own (an error for a character in a faction). 60 or more is good, -60 or less evil, else neutral (`Dispositions.SideOf`; no ±30 hysteresis until dispositions can move). Once any character is on a side, five templates are required: `encounterAtPlace` (`{date} {searcher} {company} {place}`), `encounterOnRoute` (`{date} {searcher} {company} {from} {to}`), `subdued`, `killed` and `escape` (each `{date} {character} {company}`). The milestone scenario has the Free Peoples at 100 and Mordor at -100.
- States: `CharacterState` (Active, Corrupted, Subdued, GaveUp, Killed) and `StateRules` (`Acts`, `CanChange`, `CanBeForGood`, `IsAlwaysForGood`): any state but killed can be left, and giving up can be entered "for good" (sailing West). `Run.StateOf`, `Run.SideOf` (corrupted flips the starting side) and `Run.StateChanges` (`StateChange(Tick, Character, From, To, By, ForGood)`). Every change goes through one internal path, `CharacterStates.Change`, which also moves the character: subdued into the capturing company (or a company of one if none), killed out of every company, escaped into a company of one where the captors stand.
- Encounters: a company that spots an enemy company (an active member on the opposite side) falls upon it; if both spotted each other, both are at risk. Each active character at risk makes a prowess contest against the enemy's best prowess, with 0.5 x the difference in best leadership as a bonus: winning, they escape; losing, the enemy's prowess against theirs decides subdued (enemy wins) or killed. So the outmatched are mostly taken and even fights are deadliest (0.5 / 0.25 / 0.25). Draws: streams "encounter" and "encounter capture" at (character, tick, enemy company).
- Escapes: from the day after capture, at the end of each day, stealth against the captors' best perception (stream "escape" at (character, tick, holding company)); with no active captor left, the prisoner walks free.
- Only active characters act: they alone travel, search, hide, give their factions news, have their goals scored and count as being at a place for `reaches` and `atPlace`. A company with no active members stops, even part way along a route.
- Chronicle: an encounter and its changes of state are known to the factions of both companies' active members; an escape to the escaper's faction and the captors'. Step order: move, detect, movements, sightings, encounters, escapes, anchors, end conditions.
- Seams under test: `ScenarioFile.Load` (`SideFileTests`), `StateRules` (`StateRuleTests`), `Run` on `EncounterScenario` (`EncounterTests`, `CaptivityTests`) and on the milestone scenario (`SidesTests`, golden runs). `StriderAtBreeTests` now allows runs where Frodo never reaches Bree, and `FreePeoplesSightingsTests` (ticket 11) checks only runs where the riders stay together. Golden files regenerated after merging tickets 05 and 11: at seed 1 the hobbits now never meet the riders, so they match the integration tip, and `SidesTests` covers encounters in the milestone scenario. Over 1,000 seeds Frodo still reaches Bree in 79%.
