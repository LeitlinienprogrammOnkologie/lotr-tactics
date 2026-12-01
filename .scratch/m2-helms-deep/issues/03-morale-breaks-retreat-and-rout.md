# 03: Morale breaks: retreat and rout

**What to build:** A battle ends the way design §9 describes. When an army's morale falls below the break threshold, it retreats along a route to an adjacent place with no hostile armies, preferring one its side owns. With no such route, or with morale below the rout threshold, it routs and is removed from the run (spec, "Battles"). The chronicle records retreats and routs.

**Blocked by:** 02

**Status:** done

- [x] An army whose morale falls below the break threshold leaves the battle along a route to an adjacent place with no hostile army, preferring a place its side owns. The battle ends if no army of that side is left.
- [x] An army with no route to such a place, or with morale below the rout threshold, routs and is removed from the run.
- [x] Break and rout thresholds are read from the `battles` section and validated.
- [x] The chronicle has retreat and rout entries from the scenario's templates, known to the factions present.
- [x] The glossary defines retreat and rout.

## Comments

**Done (agent):**

- Data shape (`ScenarioFile.Battles.cs`): `battles.breakThreshold` (0-100, default 30) and `battles.routThreshold` (0 to `breakThreshold`, default 10), on `BattleRules`. "Below" is strict, so a threshold of 0 turns breaking (or routing with somewhere to go) off. Templates `armyRetreats` (`{date} {army} {from} {to}`) and `armyRouts` (`{date} {army} {place}`), needed whenever the other battle templates are (armies, or an anchor that adds one). Design §16 has both rows; the glossary defines retreat and rout.
- Rule (`Battles.Break`, called right after `Round` and before the battle-ends check): every army still at the place with morale below the break threshold, good side first, then evil, each in the order they stand, retreats or routs. A retreat puts the army on the route (`OnRoute`, 0 days marched), so it is out of the battle at once and marches on to the end of the route from the next day, then decides by its goals as usual. Route choice: adjacent places where no army of the other side stands (neutral armies don't count), then a place its side owns first, then fewer travel days, then map order. It reads true army positions and owners: retreat is a rule of battle, not a decision (ADR-0002 is about decisions). With no such route, or morale below the rout threshold, the army routs: removed from `Run.Armies`. The battle ends in the same tick if that leaves a side with no army there; otherwise it goes on.
- `Battles.OneTick` takes `PlaceOwners`, shared with ticket 04 since the merge; a retreat's "place its side owns" uses ticket 04's `GarrisonSideOf`.
- Knowers: retreat and rout entries are known to the battle's factions, like the other battle entries. Order in the chronicle: battle begins, destroyed armies, retreats and routs, battle ends.
- Test helper: `ArmyScenario` carries the two new templates, and `BattleSection(...)` gained `breakThreshold` and `routThreshold`, which **default to 0 there** (not the engine's 30/10), so tests built on `BattleSection` keep fighting to destruction as in ticket 02 unless they set them. A scenario with no `battles` section plays on the engine's 30/10: `BattleTests.AMuchStrongerArmyDestroys...` now passes `BattleSection()` to keep its fight to the end. Ticket 04's `SiegeTests.Rules` helper now sets both thresholds to 0 for the same reason (merged in). Ticket 06 should check any test of its own with no thresholds set, since such armies now break.
- Decision: factions do **not** forget routed armies in this ticket. Nothing decides on army beliefs yet (ticket 09), destroyed armies (ticket 02) already leave the same stale beliefs, and `ArmyBelief.IsStaleOn` ages them out. Ticket 09 should decide, for both routed and destroyed armies, whether the factions at the battle learn the army is gone (a `LearnGone(army)` on `FactionBeliefs`).
- For later tickets: morale never recovers, so a retreated army whose goals lead back into a battle breaks again after one round (ticket 09's decisions may want to weigh that). No public record of which armies retreated or routed is kept beyond the chronicle; ticket 12's "armies broken" tally and ticket 05's "armies broken" end condition (routed or destroyed: gone from `Run.Armies`) need to add what they read. Characters at a battle (ticket 07) and leaders (ticket 06) of an army that retreats or routs aren't handled yet.
- Seams under test: loading JSON and `Run.Start`/`SimulateTick`/`Run.Complete` (`Battles/RetreatAndRoutTests`, `Battles/BattleFileTests`). The golden runs, target shares and speed check are unchanged; after merging ticket 04 the whole suite passes (881, 4 skipped for missing map layers).
