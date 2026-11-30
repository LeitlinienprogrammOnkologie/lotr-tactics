# 09: Factions hold beliefs, and detection produces sightings

**What to build:** Each faction keeps its own beliefs about where characters and companies are, and those beliefs age (design §6, ADR-0002). Each day, a detection contest between a searching company's perception and the target company's weakest stealth can produce a sighting for the searcher's faction. Each chronicle entry records which factions know about it. The CLI can print the true chronicle or one faction's view of it.

**Blocked by:** 03

**Status:** ready-for-agent

- [ ] Characters carry the five ratings: prowess, stealth, perception, leadership and persuasion. A contest's chance of success is a logistic curve of the rating difference plus modifiers, drawn from the keyed random source (design §9).
- [ ] Detection happens between companies at the same place or on the same route. A success creates a sighting with its date and position.
- [ ] Beliefs hold last-known positions and how old they are. Nothing outside the belief system reads true positions on a faction's behalf.
- [ ] The CLI prints the true chronicle by default, and on request a faction's view, which shows only the entries that faction knows about.
- [ ] Tests cover a sighting being made, a belief going stale, and a faction's view hiding what it doesn't know.
