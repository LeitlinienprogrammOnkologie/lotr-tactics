# 05: Main factions

**Part:** 5A

**What to build:** A character names their main faction (P5; spec, "Main factions, regions and edge places"; ADR-0008, amended).

**Blocked by:** 04

**Status:** ready-for-agent

- [ ] A scenario uses characters' `faction` or factions' `members` throughout. Both in one scenario is a load error naming the field.
- [ ] A faction's members are then in the scenario's order of characters, and everything that reads them works as before.
- [ ] An unknown faction, and a faction's leader or line of succession naming someone of another faction, are load errors.
- [ ] The invented test world gains characters who name their factions. Its golden run is regenerated only if this changes it, and the change is reviewed.
- [ ] The Done section answers the Wheel of Time check in a line or two (ADR-0008, amended).
- [ ] The slices' golden runs, target shares and speed checks, and the browser's golden-run check, pass unchanged.
