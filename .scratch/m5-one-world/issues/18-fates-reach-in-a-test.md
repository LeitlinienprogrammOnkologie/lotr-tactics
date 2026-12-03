# 18: Fate's reach in a test

**Part:** 5B

**What to build:** A test helper measures how far points move an arc's main outcome, and the Ember War plays with the new price (spec, "Reach", "Rules").

**Blocked by:** 14

**Status:** ready-for-agent

- [ ] The helper takes a scenario, an outcome and a list of placements, and gives the shift on both seed ranges.
- [x] The Ember War uses the odds price. Its six anchors are certain, so none is a hinge, and it gains a hinge of its own. Its golden run is regenerated and reviewed.
  - Done in ticket 14, whose WebAssembly check needed it. Its certain anchors are eight by now (07 and 08 added some), and the hinge is `the-smoke-at-scorchgate`. Seed 1 misses it, so the golden run came out the same to the byte, and a second one has points on the hinge.
- [ ] A test shows a point for and a point against moving its outcome, early and late.
- [ ] The Done section answers the Wheel of Time check in a line or two (ADR-0008, amended).
- [ ] The slices' golden runs, target shares and speed checks, and the browser's golden-run check, pass unchanged.
