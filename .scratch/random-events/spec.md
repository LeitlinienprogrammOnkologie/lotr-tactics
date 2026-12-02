# Random events: incidents at places and on the way

**Status:** needs-triage

## Problem Statement

Today the only things that happen in a run besides travel, detection, encounters and battles are **anchors**: a handful of canonical events per scenario, each tied to named characters and rolling at most once. Between anchors the world is quiet. A company can walk from Hobbiton to Rivendell, or an army march from Isengard to the Deep, and meet nothing but the enemy. Runs feel samey, places feel like names on a graph, and the chronicle has little colour between the big moments.

## Solution

Add **incidents**: small, non-canonical events drawn at random for a company or an army where it stands or travels. Each day, every company and army has a small chance of meeting one. If it does, one is drawn from what fits where it is:

- **Place incidents** belong to one place. Every place has at least three, and each can happen at most once per run. A company or army meets them on a day it comes to the place, stopping there or passing through.
- **Common incidents** can happen anywhere: at any place or on any route, optionally limited to some terrains, sides or kinds of subject. Each can happen to a company or army at most once per run, and after it happens nobody meets it for a cooldown.

Incidents only nudge a run. They shift hope and will, cost a company or army part of a day, give away a company's whereabouts or tell it where an enemy is, and wear down or hearten an army. They never kill, capture, move characters or hand over items. Canon and the big turns stay with anchors.

Incidents are outside Fate. Fate still acts only on anchors (design §3), so the fate budget keeps its meaning and the anchor panel isn't flooded.

The decisions in this spec were agreed with the user on 1 December 2026: light nudges only, outside Fate, for companies and armies, and place incidents once per run while common incidents recur. On 2 December 2026, after reading the first tuned chronicles, the user changed two of those rules: place incidents go to those who come to a place, not to those waiting there, and a common incident recurs for others but never comes to the same company or army twice.

## Term

**Incident**: a small, non-canonical event drawn at random for a company or an army where it stands or travels, such as foul weather, a helpful farmer or a spy at an inn. It only nudges the run, and Fate can't act on it.
_Avoid_: Random event, encounter (that's a fight between companies), happening, scripted event

**Place incident** and **common incident** are its two kinds. The user confirmed the term on 2 December 2026, and the glossary defines all three.

## User Stories

### Fate, the player

1. As Fate, I want companies and armies to meet small incidents along the way, so that every run reads differently even when the anchors fall the same way.
2. As Fate, I want each place to have incidents of its own, so that Bree feels different from the Midgewater Marshes and the Hornburg from the Fords of Isen.
3. As Fate, I want incidents to nudge the run without deciding it, so that my placements on anchors still matter most.
4. As Fate, I want incidents in the chronicle, written in the scenario's voice, so that I can read what happened on the road.
5. As Fate, I want the chronicle seen from one faction to show only the incidents that faction knows of, as with every other entry.

### Scenario author

6. As a scenario author, I want to write place incidents in a data file beside the map, keyed by place, so that every scenario on that map shares them, and the map import doesn't overwrite them.
7. As a scenario author, I want to write common incidents with filters for subject (company or army), side and terrain, so that midges bite only in marshes and desertions hit only armies.
8. As a scenario author, I want to set the daily incident chance and the common-incident cooldown in scenario data, so that tuning needs no code change.
9. As a scenario author, I want a scenario with no incidents section to play exactly as before, so that incidents are opt-in.
10. As a scenario author, I want clear load errors naming the bad field (an unknown place, terrain or pool, an effect that isn't allowed in an incident, a place with fewer than three incidents), so that content mistakes are quick to fix.

### Tuner

11. As a tuner, I want the batch report to show how often each incident happened, so that I can spot ones that are too common, too rare or too strong.
12. As a tuner, I want milestone 1's and milestone 2's target shares rechecked with incidents on, so that the canonical outcomes stay the usual ones.

### Developer

13. As a developer, I want every incident draw to go through the keyed random source on its own named stream, so that a run stays a pure function of scenario, seed, fate placements and engine version (ADR-0004), and switching incidents on doesn't shift any other stream's draws.
14. As a developer, I want incidents to name no characters, so that the engine stays free of Middle-earth (ADR-0005) and an incident applies to whoever meets it.
15. As a developer, I want a run's snapshot to carry incident state (place incidents that have happened, common-incident cooldowns), so that the browser can restore a run exactly.

## Implementation Decisions

### Data

- **Place incidents** live in a new file per map, `data/incidents/<map>.json`, keyed by place id. The scenario names it (`"incidents": { "file": "../incidents/westfold.json", ... }`), resolved like the map. The map stays as the import tool writes it (design §13).
- **Common incidents** live in the same file under `common`, so they can be shared too. A scenario could add its own later, but that isn't needed now.
- A scenario's `incidents` section also holds the tuning values: `dailyChance` (starting value 0.15) and `cooldown` for common incidents in days (starting value 5).
- Each incident has an id, a name, a weight (default 1), optional filters, effects and a template.
  - Filters: `subject` (`company`, `army` or either), `side` (`good`, `evil` or either), and for common incidents `where` (`place`, `route` or either) and `terrain` (a list, checked against the route a subject is on).
  - Every place in the map must have at least three place incidents that some subject could meet. A place may have more.
- Templates have the slots `{date}`, `{subject}` (the company's or army's name), `{place}` or `{from}`/`{to}`, and `{character}` where an effect picked one member.

### Drawing

- At the end of each day, after the anchors' end-of-day roll and before captures and the ending checks, each company with an acting member and each army in the run draws once against `dailyChance`. Companies go in run order, then armies. A company marching with an army draws nothing of its own, and its army draws instead.
- On a hit, one incident is drawn, by weight, from those that fit:
  - the incidents, not yet happened in the run, of the place the subject came to that day, stopping there or passing through (the last, if several); a subject that stayed where it was all day came to no place
  - where it stands at the end of the day: at a place, common incidents that allow `place`; on a route, common incidents that allow `route` and the route's terrain
  - in both cases, only incidents whose subject and side filters pass, and only common incidents that aren't on cooldown and that the subject hasn't met before
- If nothing fits, nothing happens. That's the "if any" case.
- Draws are keyed by (tick, subject id) on a new `incidents` stream. Picking a member for a one-character effect uses the same key and a different draw.
- Once a place incident happens, it's spent for the run, whoever met it. A common incident's cooldown is per run, not per subject, and a subject never meets the same common incident twice.
- No template a company can meet makes the company's name the subject of a verb: a company can be one character or several.

### Effects (the light set)

Every effect acts on the subject that met the incident. None of them names a character.

| Effect | Applies to | What it does |
| --- | --- | --- |
| `adjustPool` | company | Hope or will of every acting member, or of one drawn member (`who: "all" \| "one"`), by a set amount. An incident never takes a pool below 1, so it can't by itself make anyone give up or be corrupted. |
| `delay` | company or army | The subject loses part of its next day's travel (`days`, 0 to 1). |
| `giveAway` | company | Every faction of the other side gains a sighting of the company where it is, as detection would give. |
| `learn` | company or army | The subject's factions gain a sighting of the nearest hostile company or army within `reach` travel days, if there is one. |
| `adjustArmy` | army | Strength by a fraction (−0.1 to +0.1) and morale by an amount. Strength never drops below 1. An incident never takes morale below the break threshold, so it can't break an army on its own. |

No incident kills, subdues, moves a character, changes a goal or disposition, or touches an item. The loader rejects any other effect kind in an incident.

### Knowledge and chronicle

- An incident's entry is known to the subject's factions.
- A `giveAway` is also known to the factions that gained the sighting.
- Each incident's own template writes the entry. A `learn` that finds no one, or an effect with no one to act on, is silent rather than noted as skipped: an incident is colour, not canon.

### Run, snapshot, batch and CLI

- The run exposes the incidents that have happened, as (incident id, tick, subject).
- The snapshot carries the spent place incidents, the common-incident cooldowns and which common incidents each subject has met.
- The batch report gains an incidents tally: how many runs saw each incident, and the first seed that did. `run` prints incidents in the chronicle as usual.

### Content

- Claude drafts the place incidents for all 26 places (17 on the road to Rivendell, 9 in the Westfold), at least three each, plus about 15 common incidents. They're written in our own words, never quoting the books, and never repeating an anchor (design §13).
- They're non-canonical colour in keeping with each place: rain on the East Road, gossip at the Prancing Pony, midges in the Midgewater Marshes, a cold wind on the Barrow-downs, Dunlendings deserting in the night, a farmer's warning in the Westfold.
- The user reviews the list, as with the anchor lists (`docs/m1-anchors.md` and `docs/m2-anchors.md`), in a new `docs/incidents.md`.

### Docs

- Glossary: add **incident**, **place incident** and **common incident**.
- Design: add §4.1 on incidents, a line in §3 that Fate does not act on them, the new tuning values in §16, and a line in §11 that incidents produce chronicle entries.
- ADR-0007: incidents are outside Fate and can't change a state. It records the trade-off of keeping incidents light, so that canon and Fate stay meaningful, at the cost of less drama.

## Testing Decisions

- **The run is the seam**, as in milestones 1 and 2. Load a scenario from JSON, run ticks, and assert on the chronicle, pools, beliefs, armies and the incidents that have happened.
- **Synthetic scenarios** on the test travel map with `dailyChance: 1` and one fitting incident make the rules deterministic to test. They cover:
  - a place incident happens and is then spent
  - a common incident's cooldown
  - each filter
  - each effect, including the pool floor and the morale floor
  - the knowers of each entry
  - companies marching with an army
  - nothing fitting
- **File tests** cover every load error, as the existing `ScenarioFile` tests do.
- **Regression**: with no incidents section, every golden run, target share and the speed check stay unchanged. That check comes before incidents are switched on in the milestone scenarios.
- **Content tests**: every place in both maps has at least three incidents, and every template fills its slots.
- **Milestone tests**: once incidents are on, the golden runs are re-pinned (with the user's approval of the new chronicles), the target shares are rechecked, and the 1,000-runs-in-a-minute speed check still passes.

## Out of Scope

- Fate placements on incidents, or a global calm-or-wild dial.
- Incidents that kill, capture, move characters, change goals, sway dispositions or move items.
- Incident chains (one incident unlocking another), and incidents with date windows or preconditions on anchors.
- Viewer UI beyond the chronicle (no incident markers on the map).
