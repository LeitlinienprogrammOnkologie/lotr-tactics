# 04: Delays and news

**What to build:** The rest of the light effects (spec, "Effects"):

- `delay`: the subject loses `days` (0 to 1) of its next day's travel or march.
- `giveAway`: every faction of the other side gains a sighting of the company where it stands, as detection would give. The entry is also known to them.
- `learn`: the subject's factions gain a sighting of the nearest hostile company or army within `reach` travel days, if there is one. If there's no one, the effect is silent.

**Blocked by:** 01

**Status:** needs-triage

- [ ] A delayed company or army covers less ground the next day, by the set fraction, and then travels normally.
- [x] After `giveAway`, the other side's factions believe the company is where it is, and hunters act on it. The entry is known to those factions.
- [x] After `learn`, the subject's factions believe the nearest hostile company or army within reach is where it truly is. Beyond reach, nothing is learned and nothing is noted.
- [ ] Load errors name the field: `days` out of range, a negative `reach`, or `giveAway` on an army-only incident.

## Comments

- 2026-12-01: Built (branch `re-04`) for companies; the army criteria wait on ticket 03. What later tickets must know:
  - **Model**: `Delay(decimal Days)`, `GiveAway`, `Learn(decimal Reach)` in `Incidents/DelayAndNewsEffects.cs`; data kinds `delay`, `giveAway`, `learn` in `ScenarioFile.IncidentNewsEffects.cs` (errors `...days must be from 0 to 1`, `...reach must be 0 or more`). Run side in `Runs/Run.IncidentNews.cs`; `Run.Apply` has one case each.
  - **Delay**: pending delays live in `Run._delays` by subject id, added up within a day to at most 1, and are spent by the next day's `Travel.OneTick`/`March.OneTick` (new `delay` parameter: the day's budget is `1 - delay`), then cleared after the march. A company or army delayed by a whole day makes no decision that day; place anchors still roll in the end-of-day roll. Delays are not in the snapshot (ticket 05 may want them there, as a run restored mid-way would otherwise lose a pending delay).
  - **giveAway**: every faction on the other side from one of the company's factions (and not its own) gains a `Sighting` with the company itself as searcher (`Sighting` doc updated), and is added to the entry's knowers.
  - **learn**: nearest by `Map.TravelDaysBetween(Position, Position)` (`Maps/MapDistances.cs`, internal; on the same route it measures straight along it). Candidates: companies with a member who acts and a faction opposing one of the subject's, in run order, then armies of an opposing side (position in travel days), first of equals wins; companies marching with an army count. Each subject faction gains a `Sighting`/`ArmySighting` with the subject as searcher. Nothing in reach: no belief, no extra entry (the incident's own entry is still written).
  - **After 03 lands** (not done here because 03 isn't on `random-events` yet): give `GiveAway` `internal override SubjectKind? ActsOnlyOn => SubjectKind.Company;`, so 03's `SubjectFilter` rejects it on an army-only incident (criterion 4's last part; add a row to `IncidentNewsFileTests`), and make its `Apply` case `case GiveAway when meeting.Company is { } company:`. `Delay` and `Learn` act on either and use only `meeting.Subject`, and `MarchArmies` already reads `DelayOf(army.Id)`, so armies need no code, only tests: an army meeting a `delay` marches `1 - days` the next day, and an army meeting a `learn` teaches its faction (criterion 1's army half, and `learn` for an army subject).
