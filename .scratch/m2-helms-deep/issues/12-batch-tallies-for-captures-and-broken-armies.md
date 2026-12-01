# 12: Batch tallies for captures and broken armies

**What to build:** Tuning can see what decides a battle (spec, "Batch report and CLI"). The batch report and the `batch` command gain two tallies beside the existing ending and anchor tallies: for each place, how many runs saw it change owner, with the first seed; and for each army, how many runs saw it retreat, rout or be destroyed, with the first seed.

**Blocked by:** 05

**Status:** done

- [x] A batch over a scenario with armies reports place captures and broken armies, with run counts and first seeds, in a fixed order.
- [x] The `batch` command prints both tallies. A scenario without armies prints its report exactly as now.
- [x] Milestone 1's batch tests and speed check pass unchanged.

## Comments

**Done (agent):**

- API: `BatchReport` gains init properties `Captures` (`PlaceCaptureTally(Place, Name, Runs, FirstSeed)`) and `BrokenArmies` (`BrokenArmyTally(Army, Name, Runs, FirstSeed)`), both defaulting to `[]`, so existing constructor calls compile unchanged. `Batch.Complete` fills them straight off `Run.Captures` and `Run.BrokenArmies`. `Runs` counts runs, not events: a place taken and retaken in one run counts once, as does an army that retreats and later routs.
- Rows: every place on the map, in map order, and every army the scenario fields (`Scenario.FieldedArmies`, new internal: scenario armies in scenario order, then anchor-added armies in anchor order), zero rows included, as the anchor table includes anchors that never rolled. A scenario that fields no army, neither at the start nor by an anchor, gets both lists empty and its text is byte-identical to milestone 1's.
- Decision: one "broken" count per army, retreat, rout and destruction together (the ticket's wording). If tuning Helm's Deep needs them apart, add columns to `BrokenArmyTally` from `BrokenArmy.How`. An army an anchor removes is not broken (ticket 05).
- Text: after the ending table, a blank line, `Place   Captured   First seed   Name`, a blank line, `Army   Broken   First seed   Name`, each printed only when non-empty. The `batch` usage text gained one sentence.
- Seams under test: `Batch.Complete` (`Batches/BatchArmyTallyTests`), `BatchReport.ToText` (`Batches/BatchReportTests`) and `Program.Run` (`Cli/BatchTallyLinesTests`, exact output for a scenario with and without armies). Milestone 1's batch tests, golden runs, target shares and speed check are unchanged; the whole suite passes (944, 4 skipped for missing map layers; 962 after merging ticket 07). Merging ticket 07, `Scenario.FieldedArmyOrNull` now reads `FieldedArmies` too.
