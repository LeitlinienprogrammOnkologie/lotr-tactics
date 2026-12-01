# 15: Helm's Deep anchors

**What to build:** The book events of the Westfold war become anchors with preconditions and base probabilities (spec, "Map and scenario data"; ADR-0001):
- the second battle of the Fords of Isen scattering the Westfold's defenders
- Gandalf leaving the king's company to seek Erkenbrand
- the Huorns gathering at the mouth of the Deeping-coomb
- Gandalf and Erkenbrand arriving at dawn
- the Huorns swallowing the broken host
- a non-canonical anchor with a near-zero base probability, such as Isengard breaching the Hornburg's gate, for Fate to raise

Each anchor's description and chronicle text is in our own words.

**Blocked by:** 10, 11, 14

**Status:** ready-for-agent

- [ ] Each anchor has a test showing it rolls when its preconditions arise, applies its effects when it fires, and never rolls when they don't arise. Prior art: milestone 1's per-anchor tests.
- [ ] An anchor review list test lists every anchor with its preconditions, base probability and canonical basis, for the user to review (design §13). A milestone document describes the anchors.
- [ ] Fate placements on these anchors work from the CLI, and the golden run with placements is pinned.
- [ ] The golden runs are regenerated from real runs, and the change is explained.
