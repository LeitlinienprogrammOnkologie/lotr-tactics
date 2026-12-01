# 12: Batch tallies for captures and broken armies

**What to build:** Tuning can see what decides a battle (spec, "Batch report and CLI"). The batch report and the `batch` command gain two tallies beside the existing ending and anchor tallies: for each place, how many runs saw it change owner, with the first seed; and for each army, how many runs saw it retreat, rout or be destroyed, with the first seed.

**Blocked by:** 05

**Status:** ready-for-agent

- [ ] A batch over a scenario with armies reports place captures and broken armies, with run counts and first seeds, in a fixed order.
- [ ] The `batch` command prints both tallies. A scenario without armies prints its report exactly as now.
- [ ] Milestone 1's batch tests and speed check pass unchanged.
