# 09: Bound, and returned to maker

**Part:** 5A

**What to build:** Destroying an item can take characters and armies with it, and its maker holding it again changes the war (spec, "Items"; design §5).

**Blocked by:** 07, 08

**Status:** ready-for-agent

- [ ] **Bound**: on destruction, the bound characters are killed for good and the bound factions' armies lose the morale the data gives, with entries for each. An army whose morale breaks outside a battle does what the Done section records.
- [ ] **Returned to maker**: the first time the maker holds it again, their faction's armies gain the strength and morale the data gives. While they hold it, the hope of every character on a side hostile to the maker's falls each day by the rate the data gives.
- [ ] Hostility is read as it stands that day.
- [ ] The invented test world gains a run in which such an item is destroyed and one in which it comes back to its maker. Its golden run is regenerated only if this changes it, and the change is reviewed.
- [ ] The Done section answers the Wheel of Time check in a line or two (ADR-0008, amended).
- [ ] The slices' golden runs, target shares and speed checks, and the browser's golden-run check, pass unchanged.
