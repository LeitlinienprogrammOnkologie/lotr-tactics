# 14: Tune and close milestone 3

**What to build:** Batch runs tune Rohan and the Ents until the canonical end, Isengard's armies broken, is the most common but not certain. Then the milestone closes on its exit checks (spec, "Targets" and "Further Notes"; design §15). The values to tune are:

- Fangorn's starting disposition and resistance
- `sway.leaderPull`, `sway.envoyShift` and `sway.harmShift`
- the Ents' and tree-fellers' strengths
- the anchors' probabilities

**Targets**, over seeds 1–1,000 and again over 1,001–2,000, with no fate placements:

- Isengard's armies broken in 45–65% of runs, and the most common ending.
- The Hornburg falls in 15–35%.
- Time runs out in at most 30%.
- Fangorn ends on the good side in 65–85%.
- Rohan ends on the good side in at least 90%.

The user took these with the recommendations on 1 December 2026, and can revise them before tuning starts.

**Blocked by:** 08, 11, 13

**Status:** ready-for-agent

- [ ] A batch report over both seed ranges meets the targets, and a test checks them on both.
- [ ] Fate visibly moves outcomes. A test shows that lowering the Ents' march by 50 points lowers the canonical share by at least 15 points, and that lowering Théoden's healing by 50 points raises the Hornburg falling by at least 10 points.
- [ ] The speed check passes: 1,000 runs in under a minute.
- [ ] `docs/m3-tuning.md` records the final numbers, what was tried and the reasons, as milestones 1 and 2's tuning documents do. It includes how the Entmoot's sway splits between the hobbits and the tree-fellers.
- [ ] Docs are updated:
  - design §14 gets a tuning line for the slice
  - design §16 gets the leader's pull, envoy shift, harm shift and resistance values
  - design §17 lists stall and despair from beliefs as deferred
  - the regenerated golden runs, in both .NET and `golden-runs.json`, are noted
- [ ] Every exit check is an automated test, and the whole suite passes, milestones 1 and 2's included.

## Comments
