# 05: Places change owner, and the new end conditions

**What to build:** A battle can win a place. At the end of a tick, a place whose owner's side has no army there, and where an army of the other side stands, passes to that army's faction. A place with no owner goes to the first army of either side to hold it alone. Two new end conditions let a scenario end on this: a place owned by a faction or side, and all of a faction's armies broken (spec, "Battles" and "End conditions").

**Blocked by:** 03

**Status:** ready-for-agent

- [ ] A place changes owner at the end of the tick in which only the other side's armies are there. The chronicle has an entry known to the old and new owners.
- [ ] A place with no owner goes to the first army of either side to hold it alone.
- [ ] A "place owned by" end condition, naming a place and a faction or a side, ends the run when it holds.
- [ ] An "armies broken" end condition, naming a faction, ends the run once that faction has fielded armies and none remain, whether they routed or were destroyed.
- [ ] End conditions are checked before last stands and the stall rule, as now. Armies never count towards the ending rule, and a test shows a side with armies but no active characters still falls.
- [ ] Bad end-condition data fails to load, naming the field.
