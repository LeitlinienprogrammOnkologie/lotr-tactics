# 04: Delays and news

**What to build:** The rest of the light effects (spec, "Effects"):

- `delay`: the subject loses `days` (0 to 1) of its next day's travel or march.
- `giveAway`: every faction of the other side gains a sighting of the company where it stands, as detection would give. The entry is also known to them.
- `learn`: the subject's factions gain a sighting of the nearest hostile company or army within `reach` travel days, if there is one. If there's no one, the effect is silent.

**Blocked by:** 01

**Status:** needs-triage

- [x] A delayed company or army covers less ground the next day, by the set fraction, and then travels normally.
- [x] After `giveAway`, the other side's factions believe the company is where it is, and hunters act on it. The entry is known to those factions.
- [x] After `learn`, the subject's factions believe the nearest hostile company or army within reach is where it truly is. Beyond reach, nothing is learned and nothing is noted.
- [x] Load errors name the field: `days` out of range, a negative `reach`, or `giveAway` on an army-only incident.

## Comments

- 2026-12-01: Built (branch `re-04`), merged with tickets 02 and 03. What later tickets must know:
  - **Model**: `Delay(decimal Days)`, `GiveAway` (`ActsOnlyOn => Company`, so 03's subject check rejects it on an army-only incident), `Learn(decimal Reach)` in `Incidents/DelayAndNewsEffects.cs`; data kinds `delay`, `giveAway`, `learn` in `ScenarioFile.IncidentNewsEffects.cs` (errors `...days must be from 0 to 1`, `...reach must be 0 or more`). Run side in `Runs/Run.IncidentNews.cs`; `Run.Apply` has one case each, before 03's catch-all for the wrong kind of subject.
  - **Delay**: pending delays live in `Run._delays` by subject id, added up within a day to at most 1, and are spent by the next day's `Travel.OneTick`/`March.OneTick` (new `delay` parameter: the day's budget is `1 - delay`, in march days for an army), then cleared after the march. A subject delayed a whole day makes no decision that day; anchors that need a company at a place still roll in the end-of-day roll. Pending delays are not in the snapshot: ticket 05 may want them there, since a run restored mid-way would lose one.
  - **giveAway**: every faction other than the company's own, on the other side from one of `IncidentSubject.Sides`, gains a `Sighting` with the company itself as searcher (`Sighting` doc updated) and is added to the entry's knowers. On an army (an incident for either) it is silent.
  - **learn**: nearest by `Map.TravelDaysBetween(Position, Position)` (`Maps/MapDistances.cs`, internal; on the same route it measures straight along it). Candidates: companies with a member who acts and a faction on the other side from one of the subject's sides, in run order, then armies of the other side (position in travel days); the first of equals wins; companies marching with an army count. Each subject faction gains a `Sighting`/`ArmySighting` with the subject as searcher. With no one in reach: no belief, no extra entry (the incident's own entry is still written).
  - Tests: `IncidentDelayTests`, `IncidentNewsTests`, `IncidentNewsFileTests`; JSON helpers in `LightEffects`.
