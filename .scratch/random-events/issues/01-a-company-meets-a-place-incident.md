# 01: A company meets a place incident

**What to build:** The thinnest path through incidents end to end (spec, "Data", "Drawing"). A scenario can name an incidents file and set `dailyChance`. Each place in that file can list place incidents. At the end of each day, each company with an acting member draws against the chance. On a hit, it meets one of the incidents of the place it stands at that hasn't happened yet, picked by weight. The incident writes its template to the chronicle, known to the company's factions, and applies `adjustPool` (hope or will, all members or one drawn member, never below 1). A place incident happens at most once per run. This ticket also records the term in the glossary, adds design §4.1 and writes ADR-0007.

**Blocked by:** none

**Status:** needs-triage

- [ ] A scenario with no `incidents` section plays exactly as before: every golden run, target share and the speed check are unchanged.
- [ ] With `dailyChance: 1`, a company standing at a place with an incident meets it that day. The entry is in the chronicle, known only to the company's factions, and the pools moved.
- [ ] A spent place incident never happens again in the run, and a place whose incidents are all spent yields nothing.
- [ ] `adjustPool` with `who: "one"` picks a member with a seeded draw. No incident takes a pool below 1.
- [ ] Draws use a new `incidents` stream keyed by (tick, company id), and two runs on the same seed give the same incidents.
- [ ] The run exposes the incidents that have happened (id, tick, subject).
- [ ] Load errors name the field: an unknown place, a bad pool, a disallowed effect kind, a missing template slot, or a chance outside 0 to 1.
- [ ] The glossary has **incident** (with the user's confirmation of the term), design §3 and §4.1 cover incidents, and ADR-0007 records that incidents are outside Fate and can't change a state.

## Comments

- 2026-12-01: The user confirmed the term **incident** (with **place incident** and **common incident**) for the glossary.
