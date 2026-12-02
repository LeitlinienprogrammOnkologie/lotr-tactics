# 11: Close milestone 4

**What to build:** Check the milestone's exit conditions, bring the docs in line with what was built, and close it (spec; design §15).

**Blocked by:** 01, 02, 03, 04, 05, 06, 07, 08, 09, 10

**Status:** ready-for-agent

- [ ] The whole suite passes. Against master before milestone 4, the slices' golden runs, per-anchor tests, target shares on both seed ranges and speed checks are unchanged, and so is the browser's golden-run check. The only expected files that changed are the batch tally's headers, the snapshot golden's new fields and the fixtures' new paths.
- [ ] The design (§4, §5, §8, §9, §10, §11, §14) and the glossary match what was built. The spec gains a "Decided during implementation" section, as milestone 3's has, recording each choice that differs from its "Proposed:" decisions.
- [ ] ADR-0002's amendment covers hostility as open to see (ticket 05). ADR-0008 still describes what was built.
- [ ] A code review checks the milestone against the spec and against ADR-0002, ADR-0003, ADR-0004, ADR-0005 and ADR-0008. Its fixes are made or recorded as declined, as milestone 3's were.
- [ ] Each ticket's status is `done`, and so is the spec's.
