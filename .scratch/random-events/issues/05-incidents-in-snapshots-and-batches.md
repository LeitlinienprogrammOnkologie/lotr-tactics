# 05: Incidents in snapshots and batch reports

**What to build:** Incident state survives snapshots, and tuners can see incidents in batch reports (spec, "Run, snapshot, batch and CLI"). The run snapshot carries the spent place incidents and the common-incident cooldowns, so restoring a run in the browser goes on exactly as the original. The batch report gains an incidents tally: how many runs saw each incident, and the first seed that did. The CLI prints it.

**Blocked by:** 02, 03, 04

**Status:** needs-triage

- [ ] A run snapshotted and restored mid-way meets the same incidents as one that never stopped.
- [ ] The batch report lists each incident with its run count and first seed, and `batch` prints it.
- [ ] The browser golden-run check still passes.
