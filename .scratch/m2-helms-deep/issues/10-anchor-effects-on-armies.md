# 10: Anchor effects on armies

**What to build:** Anchors can change the hosts (spec, "Anchors"; design §4). New anchor effects add an army at a place (a full army definition, with an "arrives" chronicle entry), remove an army, and adjust an army's strength or morale. As with existing effects, one that can no longer apply, such as removing an army already gone, is skipped and noted in the chronicle while the anchor's other effects still apply.

**Blocked by:** 01

**Status:** done

- [x] An anchor can add an army at a place with any field an army has. It appears there the tick the anchor fires, with an arrival entry.
- [x] An anchor can remove an army, which leaves the run with a chronicle entry.
- [x] An anchor can raise or lower an army's strength or morale, with strength kept at zero or above and morale within 0–100.
- [x] An effect on an army that isn't in the run is skipped and noted, and the anchor's other effects still apply.
- [x] Bad effect data fails to load, naming the field: an unknown army or faction, an army id that clashes with another, or a bad strength or morale.

## Comments

**Done (agent):**

- Data shape (doc comment in `ScenarioFile.ArmyEffects.cs`): `{ "kind": "addArmy", "army": { ...a whole army as in "armies"... } }`, `{ "kind": "removeArmy", "army": "id" }` and `{ "kind": "adjustArmy", "army": "id", "strengthBy"?: int, "moraleBy"?: number }` (each "by" not 0, at least one present). Records `AddArmy(Army)`, `RemoveArmy(Army)` and `AdjustArmy(Army, StrengthBy, MoraleBy)` in `Anchors/AnchorEffect.cs`. Army parsing is now `ArmyOf(data, where, ...)` in `ScenarioFile.Armies.cs`, shared by `armies` and `addArmy`, so ticket 06's `leader` field reaches anchor-added armies by adding it there (and `AddArmy.Involved` should then name the leader).
- Anchors are parsed before armies, so the army checks are a later pass, `CheckArmyEffects` (called in `Load` right after `Armies`): an added army's id must be unique among the scenario's armies, companies and every other added army (so no two anchors can add the same id, even as alternatives), and `removeArmy`/`adjustArmy` must name a scenario army or one an anchor adds. `Scenario.FieldedArmy(id)` (internal) finds either.
- Templates: `armyAppears` (`{date} {army} {place}`, needed once an anchor can add an army) and `armyRemoved` (`{date} {army}`, needed once an anchor can remove one). An anchor that can add an army also makes `armyDeparture`/`armyArrival` needed (ticket 01's `hasArmies` flag is now `armies.Count > 0 || AddsArmies(anchors)`); later army templates (battles, sightings) should use the same condition. An adjusted army has no entry but the anchor's own; a skipped army effect uses `effectSkipped` with the army's name as `{subject}`.
- Run: `TickContext` now carries `Armies` (the run's list); `AnchorEngine.Apply` adds (appended after the armies already in the run, at its place, marching from the next day), removes, and adjusts (strength clamped at 0, morale to 0-100). Decision: **an army adjusted to strength 0 stays in the run**; ticket 02 (destroyed at zero) should decide whether its check also catches that. An army effect on an army not in the run (not added yet, or gone) is skipped and noted, and the anchor's other effects still apply.
- Knowers decision: an anchor firing is now also known to the factions of the armies its effects act on (`KnowersOf(Anchor)` in `Run.cs`); an anchor with only army effects is therefore known to those factions, not to every faction. Milestone 1 is unaffected (no army effects). Ticket 15 should check this reads right for the Huorns (consider an `atPlace` precondition or a planted belief if Rohan must know).
- Anchors with army effects still roll only at the end of the day (or at-place for `atPlace`), so an army appears after the day's march; ticket 11's army preconditions follow the same rule unless they extend `NeedsThere`.
- Seams under test: loading JSON and `Run.Start`/`SimulateTick` (`Armies/ArmyAnchorEffectTests`). The test adds its templates by splicing `ArmyScenario.Json`, so `ArmyScenario` is unchanged. The golden runs, target shares and speed check are unchanged; the whole suite passes (826, 4 skipped for missing map layers). Design §4's effect list now says armies can be adjusted.
