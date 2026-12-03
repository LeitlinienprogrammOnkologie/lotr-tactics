# 07: A hope that runs out

**Part:** 5A

**What to build:** An active character whose hope reaches 0 gives up, with their own entry, as a will that runs out corrupts (P8; design §5).

**Blocked by:** None, can start immediately

**Status:** ready-for-agent

- [ ] It happens at the same point of the day as a failing will, in the scenario's order of characters, and a character can do only one of the two that day. The Done section records which comes first.
- [ ] The `gaveUp` template is needed once a hope can run out, and the load error says why.
- [ ] Giving up this way can be undone as any other giving up can, by an anchor that restores them.
- [ ] If a slice's golden run moves, the rule becomes scenario data, off in the slices, and the Done section says so.
- [ ] The invented test world gains a character whose hope runs out. Its golden run is regenerated only if this changes it, and the change is reviewed.
- [ ] The Done section answers the Wheel of Time check in a line or two (ADR-0008, amended).
- [ ] The slices' golden runs, target shares and speed checks, and the browser's golden-run check, pass unchanged.
