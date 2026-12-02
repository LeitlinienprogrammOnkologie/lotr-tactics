# 07: Switch incidents on and retune

**What to build:** Turn incidents on in both milestone scenarios and make sure the canonical outcomes are still the usual ones (spec, "Testing Decisions"). Add the `incidents` section to `road-to-rivendell.json` and `helms-deep.json`, run batches, tune `dailyChance`, `cooldown` and the strongest incidents' amounts, re-pin the golden runs, and record the work in `docs/m1-tuning.md` and `docs/m2-tuning.md`.

**Blocked by:** 05, 06

**Status:** needs-triage

- [x] Both scenarios have incidents on, and a typical run sees a few incidents a week of travel per company.
- [x] Milestone 1's and 2's target shares still pass. Any change to the targets is agreed with the user first.
- [x] The golden runs are re-pinned, and the user has read and approved the new chronicles.
- [x] 1,000 runs still take under a minute.
- [x] Design §16 has the settled `dailyChance` and `cooldown`, and the tuning docs record what was tried.

## Comments

- 2026-12-01: The user asked agents to run through the user gates and leave them for review at the end: draft and re-pin as needed, but leave the "user has reviewed/approved" criteria unchecked. Target shares may not be changed without the user.
- 2026-12-02: Done on `random-events`, after master (milestone 3) was merged into it; the user decided that day that incidents merge before milestone 4 and that the term is "incident". Rohan and the Ents stays without incidents: it is about to become a frozen test fixture. The re-pinned golden runs await the user's approval, so that box stays open. What the user should know:
  - **Settled values.** `dailyChance` 0.3 and `cooldown` 5 in both scenarios: about two incidents a week per company or army (the spec's 0.15 gave about one). The road to Rivendell ends with Frodo safe in 70.6% / 70.0% of runs and the Ring lost in 29.4% / 30.0%; Helm's Deep is within a point of where it was. No target changed.
  - **Two incidents changed, for the user's review** (`docs/incidents.md`, "Changed in tuning"): *campfire smoke* went from weight 0.5 to 0.1, because at 0.3 it alone raised the share lost by about six points; *blistered feet* lost its delay and happens only on a route, because its recurring delay cut Fate's Weathertop lever below the two points `MilestoneTargetTests` asks for. Both are in `docs/m1-tuning.md#incidents` with what else was tried.
  - **Anchor stories play without incidents.** `Milestone.Play` and `HelmsDeep.Play` (and `PlayUntilRolled`, `PlayUntilTick`) now hold incidents off, as do `FreePeoplesSightingsTests` and the One Ring's fast-drain copy: incidents broke their exact claims in harmless ways (a later sighting the same day, a 1% loss to a newly fielded army, hobbits who learn where the riders are and change course). Targets, levers, golden runs and snapshots still play with incidents on.
- 2026-12-02: After reading the first tuned chronicles, the user asked for three problems to be fixed, and chose the rules: place incidents now go to a company or army on a day it comes to the place, stopping there or passing through, never to one waiting there (they had gone mostly to Strider, Glorfindel and the riders waiting at Hobbiton); a common incident comes to each company or army at most once (blisters, fine weather, lame horses and bad dreams had repeated for the same subject in about half the runs); and 37 entries that made a company's name the subject of a plural verb ("Glorfindel are made welcome") are reworded, with a content test against it. Spec, design §4.1, glossary, `docs/incidents.md` and both tuning docs are updated. The settled values stay at 0.3 and 5: the road to Rivendell ends with Frodo safe in 69.0% / 70.3% of runs and the Ring lost in 31.0% / 29.7%, Fate's Weathertop lever is 2.4 points and the Nine's 7.0, and Helm's Deep is within half a point of its shares without incidents. The golden runs and the golden snapshot are re-pinned again, still awaiting the user's approval.
- 2026-12-02: The user approved the re-pinned golden chronicles, `docs/incidents.md` and the tuning, and `random-events` was merged into master.
