# 07: Switch incidents on and retune

**What to build:** Turn incidents on in both milestone scenarios and make sure the canonical outcomes are still the usual ones (spec, "Testing Decisions"). Add the `incidents` section to `road-to-rivendell.json` and `helms-deep.json`, run batches, tune `dailyChance`, `cooldown` and the strongest incidents' amounts, re-pin the golden runs, and record the work in `docs/m1-tuning.md` and `docs/m2-tuning.md`.

**Blocked by:** 05, 06

**Status:** needs-triage

- [ ] Both scenarios have incidents on, and a typical run sees a few incidents a week of travel per company.
- [ ] Milestone 1's and 2's target shares still pass. Any change to the targets is agreed with the user first.
- [ ] The golden runs are re-pinned, and the user has read and approved the new chronicles.
- [ ] 1,000 runs still take under a minute.
- [ ] Design §16 has the settled `dailyChance` and `cooldown`, and the tuning docs record what was tried.

## Comments

- 2026-12-01: The user asked agents to run through the user gates and leave them for review at the end: draft and re-pin as needed, but leave the "user has reviewed/approved" criteria unchecked. Target shares may not be changed without the user.
