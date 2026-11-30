# 09: Factions hold beliefs, and detection produces sightings

**What to build:** Each faction keeps its own beliefs about where characters and companies are, and those beliefs age (design §6, ADR-0002). Each day, a detection contest between a searching company's perception and the target company's weakest stealth can produce a sighting for the searcher's faction. Each chronicle entry records which factions know about it. The CLI can print the true chronicle or one faction's view of it.

**Blocked by:** 03

**Status:** done

- [x] Characters carry the five ratings: prowess, stealth, perception, leadership and persuasion. A contest's chance of success is a logistic curve of the rating difference plus modifiers, drawn from the keyed random source (design §9).
- [x] Detection happens between companies at the same place or on the same route. A success creates a sighting with its date and position.
- [x] Beliefs hold last-known positions and how old they are. Nothing outside the belief system reads true positions on a faction's behalf.
- [x] The CLI prints the true chronicle by default, and on request a faction's view, which shows only the entries that faction knows about.
- [x] Tests cover a sighting being made, a belief going stale, and a faction's view hiding what it doesn't know.

## Comments

**Done (agent):**

- Data: a character takes optional `ratings` (`prowess`, `stealth`, `perception`, `leadership`, `persuasion`), each from 1 to 10 and 5 where left out. A scenario takes optional `factions: [ { id, name, members } ]`; a character is in at most one faction, and one in none is factionless. A scenario with factions needs the templates `sightingAtPlace` (`{date} {searcher} {company} {place}`) and `sightingOnRoute` (`{date} {searcher} {company} {from} {to}`). The milestone scenario now has `free-peoples` (the four hobbits) and `mordor` (no members until ticket 10); its golden chronicle is unchanged.
- Contests: `Contest.Chance(rating, opposing, modifiers)` is 1 / (1 + e^(-0.5 (rating - opposing + modifiers))), and `Contest.Succeeds(random, key, ...)` settles one with the uniform draw at its key. The steepness, 0.5, is a constant to tune.
- Detection: after the companies move each tick, every company searches every other company at the same place or on the same route, with its best perception against the other's weakest stealth. The draw is keyed by the stream "detection", the searcher's id, the tick and the searched company's id (`EntityKey.Of` hashes ids). A success gives a `Sighting` to each of the searcher's factions that the other company has no member in. So companies of one faction never search each other, and a factionless company doesn't search.
- Beliefs: `FactionBeliefs` per faction, immutable, holds a `PositionBelief(Position, Tick, Date)` for every character and company it has sighted, with `AgeOn(tick)`. Only sightings change it, so it keeps the last-known position while the truth moves on. Detection is the only code that reads other companies' true positions; decisions still read only the map and the company's own position.
- Chronicle: `ChronicleEntry.KnownTo` lists faction ids in the scenario's order. The start and a date ending are known to every faction; a company's movements, and a member reaching a place, to its members' factions and any faction that sighted it that day; a sighting to the factions that made it. `Chronicle.ViewOf(faction)` and `ToText(faction)` give a faction's view. CLI: `run <scenario.json> [--seed <n>] [--faction <id>]`; an id the scenario lacks exits with 2 and names the scenario's factions.
- Seams under test: `Contest`, `ScenarioFile.Load`, `Run` (`BeliefsOf`, the chronicle's `KnownTo` and `ViewOf`) and the CLI.
- After merging ticket 06: an anchor's entry is known to the factions of the characters it names in its `atPlace` preconditions and its effects, or to every faction if it names none. A new effect type needs an arm in `Run.KnowersOf(Anchor)`. Strider is in `free-peoples`, so the hobbits don't search him at Bree.
