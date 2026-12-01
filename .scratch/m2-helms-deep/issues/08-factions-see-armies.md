# 08: Factions see armies

**What to build:** Armies are seen, so factions can act on beliefs about them (spec, "Beliefs about armies"; ADR-0002). The existing detection rule, at the scenario's reach, also finds hostile armies, with a large detection bonus against armies so that a host within reach is in practice always seen. The searcher can be a company or an army. A faction remembers each army it has seen: its last-known place, an estimate of its strength, and how old the sighting is. Sightings appear in the chronicle and in `--faction` views.

**Blocked by:** 01

**Status:** done

- [x] A company or army within detection reach of a hostile army nearly always sights it, and the sighting faction's beliefs record the army's place, estimated strength and age.
- [x] Armies search too: a hostile company within an army's reach can be sighted, through the existing contest against the company's weakest stealth.
- [x] The army detection bonus is read from the `battles` section and validated.
- [x] An army sighting that is news to the faction gets a chronicle entry known only to that faction. `run --faction` shows it to that faction and hides it from others.
- [x] Milestone 1's sightings and golden runs are unchanged.

## Comments

**Done (agent):**

- Data shape: a new top-level `"battles": { "armyDetectionBonus": 20 }` section (`ScenarioFile.Battles.cs`, `Scenario.Battles` of type `BattleRules`, default 20, must be 0 or more). Ticket 02 builds the same section in parallel: merge the two into one `BattlesData`/`BattleRules` (keep `ArmyDetectionBonus` beside 02's values). New templates `armySightingAtPlace` (`{date} {searcher} {army} {strength} {place}`) and `armySightingOnRoute` (`... {from} {to}`), needed when the scenario has armies (through `WithArmyTemplates`, so ticket 10's "or an anchor can add one" widens them too). New slot `ChronicleSlots.Strength`. Design §16 has the row.
- Rule (`Beliefs/ArmyDetection.cs`, beside the untouched company-on-company `Detection`): every company and army searches every army, and every army searches every company, in sight at the scenario's reach. Only enemies (opposite sides) search each other: a company's factions are its acting members' as before, an army's is the one it fights for, and learners are the searcher's factions opposed to one of the target's. An army has no ratings, so it searches and hides at `Ratings.Unrated` (5); a search **for an army** adds `battles.armyDetectionBonus`; an army searching a company gets no bonus and faces the company's weakest stealth. An army on a route counts its distance in the route's travel days (`DaysTravelled / MarchPace`). Draws use the existing "detection" stream keyed (searcher id, tick, target id); army ids never equal company ids, so company draws are unchanged. Ticket 06 may let an army leader's perception replace the 5.
- Beliefs: `FactionBeliefs.Armies` (by army id), `WhereIsArmy(id)` returning `ArmyBelief(Faction, Position, Strength, Tick, Date)` with `AgeOn`, `IsStaleOn` and `Place` (the place, or where it was marching to), plus `Learn(ArmySighting)` and `IsNews(ArmySighting)` (same rule as companies: whereabouts, not strength). The strength estimate is the strength when seen (no noise). For ticket 09: decide on `ctx.Beliefs.Of(faction).Armies`, filter by the belief's `Faction` side (it is on the belief, so armies added by anchors need no run lookup), and weigh `Strength`; position on a route uses days marched, like the run's armies. Beliefs are never forgotten when an army routs or is destroyed; ticket 03 may want a `LearnGone(army)`.
- Run: army detection runs right after company detection. Sightings of companies made by armies are ordinary `Sighting`s (searcher = army id): they teach beliefs, make the army's faction a knower of that company's movements that day, and are written with `sightingAtPlace`/`sightingOnRoute` (`{searcher}` is the army's name), but they are **not** passed to `Encounters` (overruns are ticket 07). Army sightings that are news are written after all company sightings, once per (searcher, army), known only to the sighting factions.
- `ArmyMarchTests.ArmiesMarchInTheOrderTheScenarioListsThem` now puts both armies on the east (they met at Brookend and would now sight each other, and, after ticket 02, fight).
- Test helper: `ArmyScenario.Json` gained `scouts: new Scouts(faction, at, Perception, Stealth, Goes)` (a one-character company "scouts"), `reach` and `battles` (raw JSON of the section), and carries the departure, arrival, encounter and army sighting templates.
- Seams under test: loading JSON and `Run.Start`/`SimulateTick` (`Armies/ArmySightingTests`, `ArmyFileTests`), and `Program.Run` with `--faction` (`Cli/FactionOptionTests`). The golden runs, target shares and speed check are unchanged; the whole suite passes (820, 4 skipped for missing map layers).
