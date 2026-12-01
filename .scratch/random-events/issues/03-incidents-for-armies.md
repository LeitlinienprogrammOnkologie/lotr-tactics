# 03: Incidents for armies

**What to build:** Armies meet incidents too (spec, "Drawing", "Effects"). After the companies, each army in the run draws against `dailyChance` and meets a fitting incident, place or common, where it stands or marches. The `subject` filter (`company`, `army` or either) decides who can meet an incident. A company marching with an army draws nothing of its own. The new effect `adjustArmy` changes strength by a fraction (−0.1 to +0.1, never below 1) and morale by an amount (never below the break threshold). An army's incident is known to its faction.

**Blocked by:** 01

**Status:** needs-triage

- [x] An army at a place, or on a route, meets a fitting incident, and companies never meet army-only incidents (and the reverse).
- [x] A company marching with an army meets no incident of its own.
- [x] `adjustArmy` moves strength and morale within the floors, so an incident alone never breaks or destroys an army.
- [x] The entry is known to the army's faction.
- [x] Load errors name the field: a strength fraction out of range, or `adjustArmy` on an incident a company could meet.

## Comments

- 2026-12-01: Built (branch `re-03`). What later tickets must know:
  - **Subject**: `IncidentSubject.Kind` (`SubjectKind.Company`/`Army`, an init property, Company by default). The file's optional `"subject": "company" | "army"` becomes a `MetBy(kind)` filter after `StandsAt`; left out, either can meet it. Ticket 02 should call `SubjectFilter(data.Subject, effects, where)` for common incidents too.
  - **Armies draw** after the companies, in `_armies` order, via `Meet(IncidentSubject, Company?)`; the army's entry is known to `[army.Faction]`. `IncidentMeeting.Company` is now null for an army: ticket 04's company-only effects should match `when meeting.Company is { } company`.
  - **Effect vs subject**: `IncidentEffect.ActsOnlyOn` (null = either). On the wrong kind of subject an effect is silent (`Run.Apply` catches it before `default`). The loader rejects an army-only effect on an incident a company could meet, and a company-only effect on an army-only incident; ticket 04 gets "giveAway on an army-only incident" by overriding `ActsOnlyOn => SubjectKind.Company`. An army never meets an incident that picks one member (`Incident.Fits`), since `{character}` could not be filled.
  - **adjustArmy** is `AdjustArmyBy(StrengthBy, MoraleBy)`, data `{ "kind": "adjustArmy", "strengthBy": -0.1..0.1, "moraleBy": n }` (one of the two needed, neither 0). Strength moves by `round(strength × fraction)`, halves away from 0, never below 1; morale down to the scenario's break threshold at the least, never lowering one already below it, and up to 100.
  - **On a route**: only place incidents exist here, so the route half of the first criterion is covered as "an army on a route draws and meets no place incident"; once ticket 02's common incidents land, a test that an army on a route meets a fitting common one should be added (the slots come from `WhereSlots`, which handles armies' routes).
  - The disallowed-kind message now lists `"adjustPool", "adjustArmy"` (`IncidentFileTests`); ticket 04's kinds will add to that line.
