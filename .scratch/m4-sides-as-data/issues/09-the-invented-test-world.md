# 09: The invented test world

**What to build:** A small invented setting in the tests, with three sides whose hostility changes during a run. It proves the engine generic without a second setting, and fails the build if a setting's assumption creeps back in (spec, "Invented test world"; [ADR-0008](../../../docs/adr/0008-whole-world-scenarios-for-any-setting.md)). Its names are invented and come from no book. It grows a case with each later generic mechanic.

**Blocked by:** 03, 04, 05, 06, 07

**Status:** ready-for-agent

- [ ] A fixture folder in the tests holds the invented world's scenario, map and calendar. The calendar is its own, not Shire Reckoning, to prove calendars are data too.
- [ ] It has three sides, such as two allied realms and a horde hostile to both, with factions, leaders, envoys, cared-about places, characters, armies and an item that corrupts. An anchor turns the allies hostile to each other partway through.
- [ ] Tests on it show, in the run:
  - a battle with three sides at one place
  - a capture by an ally's army
  - a faction swayed away from one side and toward the sides hostile to it
  - corruption to the item's named side
  - companions parting and captives walking free when the allies fall out
  - the last side standing winning
- [ ] It has a golden run (seed 1), listed in `golden-runs.json`, so the browser's golden-run check plays it too.
- [ ] A build test next to `EngineContentTests` checks that the core's source names no side: no identifier or string `Good` or `Evil` in `src/LotrTactics.Core`.
- [ ] The whole suite passes.
