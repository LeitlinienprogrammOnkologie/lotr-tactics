# 03: Morale breaks: retreat and rout

**What to build:** A battle ends the way design §9 describes. When an army's morale falls below the break threshold, it retreats along a route to an adjacent place with no hostile armies, preferring one its side owns. With no such route, or with morale below the rout threshold, it routs and is removed from the run (spec, "Battles"). The chronicle records retreats and routs.

**Blocked by:** 02

**Status:** ready-for-agent

- [ ] An army whose morale falls below the break threshold leaves the battle along a route to an adjacent place with no hostile army, preferring a place its side owns. The battle ends if no army of that side is left.
- [ ] An army with no route to such a place, or with morale below the rout threshold, routs and is removed from the run.
- [ ] Break and rout thresholds are read from the `battles` section and validated.
- [ ] The chronicle has retreat and rout entries from the scenario's templates, known to the factions present.
- [ ] The glossary defines retreat and rout.
