# 01: A company meets a place incident

**What to build:** The thinnest path through incidents end to end (spec, "Data", "Drawing"). A scenario can name an incidents file and set `dailyChance`. Each place in that file can list place incidents. At the end of each day, each company with an acting member draws against the chance. On a hit, it meets one of the incidents of the place it stands at that hasn't happened yet, picked by weight. The incident writes its template to the chronicle, known to the company's factions, and applies `adjustPool` (hope or will, all members or one drawn member, never below 1). A place incident happens at most once per run. This ticket also records the term in the glossary, adds design §4.1 and writes ADR-0007.

**Blocked by:** none

**Status:** needs-triage

- [x] A scenario with no `incidents` section plays exactly as before: every golden run, target share and the speed check are unchanged.
- [x] With `dailyChance: 1`, a company standing at a place with an incident meets it that day. The entry is in the chronicle, known only to the company's factions, and the pools moved.
- [x] A spent place incident never happens again in the run, and a place whose incidents are all spent yields nothing.
- [x] `adjustPool` with `who: "one"` picks a member with a seeded draw. No incident takes a pool below 1.
- [x] Draws use a new `incidents` stream keyed by (tick, company id), and two runs on the same seed give the same incidents.
- [x] The run exposes the incidents that have happened (id, tick, subject).
- [x] Load errors name the field: an unknown place, a bad pool, a disallowed effect kind, a missing template slot, or a chance outside 0 to 1.
- [x] The glossary has **incident** (with the user's confirmation of the term), design §3 and §4.1 cover incidents, and ADR-0007 records that incidents are outside Fate and can't change a state.

## Comments

- 2026-12-01: The user confirmed the term **incident** (with **place incident** and **common incident**) for the glossary.
- 2026-12-01: Built (branch `re-01`). What later tickets must know:
  - **Model** (`src/LotrTactics.Core/Incidents/`): `Incident(Id, Name, Place?, Weight, Filters, Effects, Template)`; `Place` is null for a common incident, and only an incident with a `Place` is spent once met (`IncidentDraws`). `Scenario.Incidents` is an `IncidentRules(DailyChance, Incidents)`, `IncidentRules.None` without a section. Ticket 02 adds `Cooldown` there.
  - **Filters** are the extension point for who and where: `IncidentFilter` records with `Admits(IncidentSubject, Map)`; an incident fits when all admit. A place incident gets `StandsAt(place)` from the loader. Tickets 02 and 03 add `side`, `where`, `terrain` and `subject` filters as new records plus a line in the loader. `IncidentSubject(Id, Name, Position, Factions)` is built in `Run.Meet`; add `Side`/kind there as needed.
  - **Effects**: data kinds are the `[JsonDerivedType]`s on `IncidentEffectData` (`ScenarioFile.IncidentEffects.cs`); the "disallowed kind" error lists them from the context, so adding a kind is one attribute, a record and a case in `IncidentEffectOf`. Domain effects derive from `IncidentEffect`; the run applies them in `Run.Apply(IncidentEffect, IncidentMeeting)` (`Run.Incidents.cs`). `IncidentMeeting.KnownTo` is mutable so `giveAway` can add knowers. `adjustPool` is `AdjustCompanyPool(Pool, By, Who)`, `who` required (`"all"`/`"one"`); one member is drawn once per incident and named by `{character}`.
  - **Draws**: stream "incidents", key (subject id, tick), index 0 = chance, 1 = weighted pick, 2 = member. Candidates are walked in `Scenario.Incidents.Incidents` order (map place order, then file order); put common incidents after the place ones.
  - **Order in the day**: `MeetIncidents()` runs after `SettleLeaderless()` and before `SettleCaptures()`. Companies marching with an army already draw nothing (`MarchesWithAnArmy`); ticket 03 adds the armies' loop after the companies'.
  - **Templates**: a place incident may use `{date} {subject} {place}`, plus `{character}` only if an effect picks one member. `Run.WhereSlots` already gives `{from}`/`{to}` on a route for ticket 02. Entry kind is `"incident"`.
  - **Not done here**: the "at least three incidents per place" rule (ticket 06 content tests, or a loader check once content exists), snapshot state (05). The browser core now fetches the incidents file (`web/src/core/core.ts`) and `npm run core` copies `data/incidents/` if it exists.

