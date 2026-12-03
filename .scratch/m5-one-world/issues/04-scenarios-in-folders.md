# 04: Scenarios in folders

**Part:** 5A

**What to build:** A scenario can be a folder whose `scenario.json` lists its other files in order (P4; spec, "Scenarios in folders"; design §2).

**Blocked by:** None, can start immediately

**Status:** ready-for-agent

- [ ] Factions, characters, armies, items and anchors can each be split over several files, read as one scenario in the listed order.
- [ ] An anchor file names its arc, and its anchors belong to it.
- [ ] An id defined twice is a load error naming both files, and every load error names the file it's in.
- [ ] The same folder loads in the browser from text, with no directory listing.
- [ ] A single-file scenario loads as before.
- [ ] The invented test world gains a folder form that plays the same to the byte as its single file. Its golden run is regenerated only if this changes it, and the change is reviewed.
- [ ] The Done section answers the Wheel of Time check in a line or two (ADR-0008, amended).
- [ ] The slices' golden runs, target shares and speed checks, and the browser's golden-run check, pass unchanged.
