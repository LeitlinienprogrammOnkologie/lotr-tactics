# 06: Regions and edge places

**Part:** 5A

**What to build:** A map can group its places into regions and mark edge places (P6; glossary, **Region** and **Edge place**).

**Blocked by:** None, can start immediately

**Status:** ready-for-agent

- [ ] If a map declares regions, every place names exactly one, and a place with none or an unknown one is a load error.
- [ ] No army can capture an edge place. Armies and companies stand there and march from it as at any place. A capture goal on one is a load error.
- [ ] The map import recipe takes regions and edge places, and the import writes them.
- [ ] The snapshot or the map the viewer reads carries both.
- [ ] The invented test world gains regions and an edge place. Its golden run is regenerated only if this changes it, and the change is reviewed.
- [ ] The Done section answers the Wheel of Time check in a line or two (ADR-0008, amended).
- [ ] The slices' golden runs, target shares and speed checks, and the browser's golden-run check, pass unchanged.
