# 08: Item preconditions and restricted destruction

**Part:** 5A

**What to build:** Anchors can ask about items, and an item can be destroyed only where its data says (spec, "Items"; design §4, §5).

**Blocked by:** None, can start immediately

**Status:** ready-for-agent

- [ ] Preconditions hold when an item has been destroyed, and when an item is held by a character or by someone on a side, each or its opposite.
- [ ] An item with restricted destruction names one place. A `destroyItem` effect anywhere else is skipped and noted.
- [ ] Each bad field fails to load with an error naming it.
- [ ] The invented test world gains an item that can be destroyed at one place, and an anchor on its being destroyed. Its golden run is regenerated only if this changes it, and the change is reviewed.
- [ ] The Done section answers the Wheel of Time check in a line or two (ADR-0008, amended).
- [ ] The slices' golden runs, target shares and speed checks, and the browser's golden-run check, pass unchanged.
