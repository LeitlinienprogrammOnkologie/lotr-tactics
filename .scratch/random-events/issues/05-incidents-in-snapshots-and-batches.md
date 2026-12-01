# 05: Incidents in snapshots and batch reports

**What to build:** Incident state survives snapshots, and tuners can see incidents in batch reports (spec, "Run, snapshot, batch and CLI"). The run snapshot carries the spent place incidents and the common-incident cooldowns, so restoring a run in the browser goes on exactly as the original. The batch report gains an incidents tally: how many runs saw each incident, and the first seed that did. The CLI prints it.

**Blocked by:** 02, 03, 04

**Status:** needs-triage

- [x] A run snapshotted and restored mid-way meets the same incidents as one that never stopped.
- [x] The batch report lists each incident with its run count and first seed, and `batch` prints it.
- [x] The browser golden-run check still passes.

## Comments

- 2026-12-01: Built (branch `re-05`). What later tickets must know:
  - **Snapshot**: `RunSnapshot.Incidents` is an `IncidentsSnapshot(Spent, Cooldowns, Delays)`: the spent place incidents' ids in scenario order, `CooldownSnapshot(Incident, LastMet)` for every common incident that has happened (scenario order, the tick it last happened; it rests while `tick <= LastMet + cooldown`), and `DelaySnapshot(Subject, Days)` for the delays waiting for the next day (ordinal id order; empty again once the next day's march has spent them). JSON `"incidents": { "spent", "cooldowns", "delays" }`; `web/src/core/types.ts` has `IncidentsSnapshot`, and the pinned `helms-deep.seed-1.tick-1.snapshot.json` gained empty lists.
  - **"Restored mid-way"**: the core has no restore from a snapshot (a snapshot holds no beliefs); the browser rewinds by replaying from tick 0 with the inputs (ADR-0004). So `IncidentSnapshotTests.ARunSnapshottedAndRestoredMidWay...` replays to the saved snapshot's tick, checks the replayed snapshot equals the saved JSON (incident state included), then checks both go on to meet the same incidents and write the same chronicle as a run that never stopped. A checkpoint restore, if ever built, now has the incident state it needs.
  - **Batch**: `BatchReport.Incidents` is a list of `IncidentTally(Incident, Name, Runs, FirstSeed)`, every incident in `Scenario.Incidents.Incidents` order (place incidents, then common), counted once per run. `ToText` prints an `Incident / Runs / First seed / Name` table last, only when the scenario has incidents, so reports of scenarios without them are unchanged. The CLI usage says so (`BatchIncidentLinesTests`). Design §4.1 and §12 mention both.
  - Ticket 07: once the slice scenarios get incidents, the `batch` output of those scenarios grows the incidents table (re-pin anything comparing whole reports), and the golden snapshot's `incidents` lists may stop being empty if an incident happens on Helm's Deep's first day.
