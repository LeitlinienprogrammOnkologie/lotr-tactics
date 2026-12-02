# 01: The slices become test fixtures

**What to build:** The road to Rivendell, Helm's Deep, and Rohan and the Ents move out of `data/` into `tests/LotrTactics.Tests/Fixtures/<slice>/`. Each folder is self-contained, holding the scenario, its map, its import recipe and a copy of the Shire Reckoning calendar (spec, "The slices become fixtures"; [ADR-0008](../../../docs/adr/0008-whole-world-scenarios-for-any-setting.md)). No behaviour changes. This ticket only moves files and everything that finds them, so every later ticket's exactness checks run against the fixtures' new home.

**Blocked by:** The random-events effort merged into master, and master merged into this branch (spec, "Further Notes")

**Status:** ready-for-agent

- [ ] Each slice's scenario, map, import recipe, calendar copy and incident file (`data/incidents/<map>.json`, where it has one) lives in its own fixture folder. References inside the files point within the folder.
- [ ] `data/scenarios/` and the slice maps and recipes are gone from `data/`. `data/calendars/` stays.
- [ ] The tests find the fixtures through the path helpers (`RepoPaths`, each scenario's `ScenarioPath`), and `golden-runs.json` and its expected outputs point at them. `ScenarioTextTests` still covers every fixture's files.
- [ ] The map import's tests use the fixtures' recipes, still skipping without the ME-GIS layers. The import still writes positions to `data/gis/positions/`.
- [ ] The viewer still plays the three slices: its scenario list and copy script (`web/scripts/core.ts`, `web/src/core/protocol.ts`, `worker.ts`) read them from the fixtures. `npm run golden` passes.
- [ ] The milestone docs (`docs/m1-*.md` to `docs/m3-*.md`) and the CLI usage examples name the new paths.
- [ ] The empty `src/LotrTactics.Web.Engine` folder, which holds only build output, is deleted.
- [ ] The whole suite passes with no expected file changed: golden runs, target shares, speed checks and the browser's golden-run check.
