# 01: The slices become test fixtures

**What to build:** The road to Rivendell, Helm's Deep, and Rohan and the Ents move out of `data/` into `tests/LotrTactics.Tests/Fixtures/<slice>/`. Each folder is self-contained, holding the scenario, its map, its import recipe and a copy of the Shire Reckoning calendar (spec, "The slices become fixtures"; [ADR-0008](../../../docs/adr/0008-whole-world-scenarios-for-any-setting.md)). No behaviour changes. This ticket only moves files and everything that finds them, so every later ticket's exactness checks run against the fixtures' new home.

**Blocked by:** The random-events effort merged into master, and master merged into this branch (spec, "Further Notes")

**Status:** done

- [x] Each slice's scenario, map, import recipe, calendar copy and incident file (`data/incidents/<map>.json`, where it has one) lives in its own fixture folder. References inside the files point within the folder.
- [x] `data/scenarios/` and the slice maps and recipes are gone from `data/`. `data/calendars/` stays.
- [x] The tests find the fixtures through the path helpers (`RepoPaths`, each scenario's `ScenarioPath`), and `golden-runs.json` and its expected outputs point at them. `ScenarioTextTests` still covers every fixture's files.
- [x] The map import's tests use the fixtures' recipes, still skipping without the ME-GIS layers. The import still writes positions to `data/gis/positions/`.
- [x] The viewer still plays the three slices: its scenario list and copy script (`web/scripts/core.ts`, `web/src/core/protocol.ts`, `worker.ts`) read them from the fixtures. `npm run golden` passes.
- [x] The milestone docs (`docs/m1-*.md` to `docs/m3-*.md`) and the CLI usage examples name the new paths.
- [x] The empty `src/LotrTactics.Web.Engine` folder, which holds only build output, is deleted.
- [x] The whole suite passes with no expected file changed: golden runs, target shares, speed checks and the browser's golden-run check.

**Done (agent), 2 December 2026:**

- **Layout.** Each fixture folder is laid out as `data/` was, so the files keep their names and the references inside them (`../calendars/…`, `../maps/…`, `../incidents/…`) are unchanged: `Fixtures/road-to-rivendell/{scenarios,maps,incidents,calendars}/`, `Fixtures/helms-deep/` (map and incidents `westfold.json`), `Fixtures/rohan-and-the-ents/` (map `fangorn-and-the-westfold.json`, no incidents). Role names such as `map.json` were rejected: the viewer finds a map's positions by the map's file name, and the import names positions after it.
- **Recipes** point at the shared GIS data with `../../../../../data/gis/…` (layers and positions); their calibration calendar is the fixture's copy. Running the import from a fixture recipe rewrites `data/gis/positions/road-to-rivendell.json` byte for byte.
- **Tests** find fixtures through `RepoPaths.Fixture(slice, …)`. `GoldenRun.ScenarioPath` is `Fixture(scenario, "scenarios", scenario + ".json")`, so `golden-runs.json` is unchanged. `ScenarioTextTests` reads every fixture's files per slice, and now also names a missing incidents file.
- **Viewer.** `web/scripts/core.ts` merges the fixtures' folders into `public/data/`, so the page's paths (`/data/scenarios/<slice>.json`) are unchanged; `web/scripts/golden.ts` now reads what the page serves, from `public/`, rather than from the repo's `data/`.
- **Checks.** The whole .NET suite passes (1,700, none skipped on a machine with the ME-GIS layers), `npm run golden` matches all six runs, and no golden file or snapshot changed. `npm run smoke` plays all three slices, but its frame-gap check fails on this machine (150–200 ms against 100); it fails the same way on the commit before this ticket, so it is the machine's timing, not the move.
- **For later tickets:** a fixture is frozen whole; a ticket that changes a slice's data changes its fixture. `data/` now holds only `calendars/` and the ignored `gis/`, ready for the War of the Ring.
