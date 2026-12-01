# 02: Common incidents, anywhere

**What to build:** Incidents that can happen anywhere (spec, "Data", "Drawing"). The incidents file gains a `common` list. A common incident can be met at a place, on a route or both (`where`), optionally only on some route terrains (`terrain`) and by one side (`side`). When a company draws a hit, the pick is by weight from the place's unspent incidents plus the fitting common ones, or from the fitting common ones alone on a route. A common incident that happens goes on cooldown for `cooldown` days, run-wide. If nothing fits, nothing happens.

**Blocked by:** 01

**Status:** needs-triage

- [x] A company on a route can meet a common incident that allows routes and its route's terrain, and not one limited to another terrain.
- [x] The `side` filter keeps an incident to companies of that side.
- [x] A common incident doesn't recur within its cooldown, and can recur after it.
- [x] At a place, place incidents and common incidents are drawn together by weight.
- [x] Nothing fitting means no entry and no effect.
- [x] Load errors name the field: an unknown terrain, a bad `where` or `side`, or a negative cooldown or weight.

## Comments

- 2026-12-01: Built (branch `re-02`). What later tickets must know:
  - **Data**: the incidents file has `common: [...]` after `places`; ids are unique across both. A common incident may have `where` (`"place"`, `"route"` or `"either"`, the default) and `terrain` (a non-empty list of terrains some route on the map has); a place incident with either is rejected. `side` (`"good"`, `"evil"` or `"either"`, the default) works on place and common incidents alike. The section's `cooldown` is optional, 0 by default; content should set 5.
  - **Filters** (`IncidentFilter.cs`): `AtAPlace`, `OnARoute`, `OnTerrain(Terrains)` (admits anyone at a place; on a route only those terrains), `OnSide(Side)`. The side filter reads `IncidentSubject.Sides`, an init property (a company: the distinct sides of its acting members via `CharacterStates.SideOf`); ticket 03 sets it for an army to its own side. The loader adds the side filter in the shared `IncidentOf`, which also builds place incidents; ticket 03's `subject` filter fits there too.
  - **Templates**: a common incident's template may use `{place}` only with `where: "place"`, `{from}`/`{to}` only with `where: "route"`, else just `{date} {subject}` (and `{character}`).
  - **Cooldown**: `IncidentRules.Cooldown` (init property). `IncidentDraws` keeps the tick each common incident last happened (`_lastMet`); it rests while `tick <= last + cooldown`, run-wide, so with cooldown 0 nobody else meets it that same day. Ticket 05's snapshot must carry `_lastMet` beside `_spent`.
  - Tests: `CommonIncidentTests` (run) and `CommonIncidentFileTests` (load errors); `IncidentScenario` gained `FileWithCommon` and `With(incident, filters)`.
