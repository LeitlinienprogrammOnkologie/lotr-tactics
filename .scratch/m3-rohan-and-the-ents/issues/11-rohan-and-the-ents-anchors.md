# 11: Rohan and the Ents anchors

**What to build:** The scenario's anchors, each a book event with preconditions, effects, a base probability and a template in our own words (spec, "Map and scenario data", candidate anchors).

- Aragorn, Legolas and Gimli meet Gandalf in the eaves of Fangorn, from 1 March. They join him, and his goal becomes swaying Rohan.
- Éomer is arrested at Gríma's word on his return to Edoras, held by Gríma's company.
- Gandalf heals Théoden at Edoras (2 March):
  - Théoden and Éomer go free
  - the éoreds appear, led by Théoden, to protect the Hornburg
  - Gandalf, Aragorn, Legolas and Gimli join the king's company
  - Gríma's goal becomes reaching Isengard
- Saruman's host marches from Isengard, so that it leaves on 2 March.
- The Ents march on Isengard: Fangorn is on the good side and Treebeard is at Derndingle, from a date that sends them on 2 March at the earliest. This adds the Ents' army at Derndingle, led by Treebeard, to capture Isengard.
- Helm's Deep's six anchors, with the Huorns gathering now also needing Fangorn on the good side.
- Possibly one non-canonical near-zero anchor that uses the shift-disposition effect, for Fate to raise.

**Blocked by:** 10

**Status:** ready-for-agent

- [ ] Each anchor has a test showing it fires under its preconditions and applies its effects, as milestone 2's per-anchor tests do.
- [ ] Each skipped effect is noted, for example freeing Éomer when he was never arrested.
- [ ] `docs/m3-anchors.md` describes every anchor, its preconditions and base probability, with the reasoning and its Appendix B or chapter source. An anchor review list test pins the list, as `HelmsDeepAnchorReviewListTests` does.
- [ ] A batch over 1,000 seeds shows the canonical chain happening in a meaningful share of runs:
  - the Ents march
  - Théoden is freed
  - Isengard is taken
  - the Huorns come
  
  The shares are recorded for ticket 14.
- [ ] The scenario's golden run is regenerated, and a second golden run with fate placements is added.
- [ ] The user reviews the anchor list and probabilities. The tuning ticket starts from what they approve.

## Comments
