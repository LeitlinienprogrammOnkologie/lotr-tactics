# 03: Incidents for armies

**What to build:** Armies meet incidents too (spec, "Drawing", "Effects"). After the companies, each army in the run draws against `dailyChance` and meets a fitting incident, place or common, where it stands or marches. The `subject` filter (`company`, `army` or either) decides who can meet an incident. A company marching with an army draws nothing of its own. The new effect `adjustArmy` changes strength by a fraction (−0.1 to +0.1, never below 1) and morale by an amount (never below the break threshold). An army's incident is known to its faction.

**Blocked by:** 01

**Status:** needs-triage

- [ ] An army at a place, or on a route, meets a fitting incident, and companies never meet army-only incidents (and the reverse).
- [ ] A company marching with an army meets no incident of its own.
- [ ] `adjustArmy` moves strength and morale within the floors, so an incident alone never breaks or destroys an army.
- [ ] The entry is known to the army's faction.
- [ ] Load errors name the field: a strength fraction out of range, or `adjustArmy` on an incident a company could meet.
