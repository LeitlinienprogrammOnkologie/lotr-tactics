# 10: The Nazgûl hunt on Mordor's beliefs

**What to build:** The Nazgûl ride as one or more companies of the Mordor faction, with a goal to hunt the Ring-bearer. The utility AI moves them towards where Mordor believes their quarry is: the latest sighting, and a widening search as that belief goes stale (design §7). Targeting an item instead of a character comes with items in ticket 13.

**Blocked by:** 09

**Status:** done

- [x] The hunt goal scores actions only from the hunting faction's beliefs, never from true positions. A test shows the Nazgûl failing to find a company Mordor has no sighting of, except by chance detection while searching.
- [x] With a fresh sighting, the hunters head for it. With a stale one, they search the area around it.
- [x] The chronicle reports the Nazgûl's movements. They're tagged as known only to Mordor unless someone else detects the riders.

## Comments

**Done (agent):**

- Data: a character goal `{ "kind": "hunt", "character", "staleAfter", "searchWidening", "weight" }`. `staleAfter` is how many days old a sighting can be and still be ridden for (0 or more); `searchWidening` is how many travel days the search reaches further out for each day the sighting has been stale (more than 0). Loading rejects an unknown quarry and a character hunting themselves.
- Decisions: `CompanyDecisions.Choose` now takes a `DecisionContext` (scenario, tick, keyed randomness, every faction's beliefs at the start of the tick) and no true position of any other company. A hunt goal reads only its member's faction's belief about the quarry, `WhereIs(character)`, and scores actions like a "reach a place" goal towards a destination from `Hunting.Destination`:
  - fresh (age <= `staleAfter`): the sighted place, or, for a sighting on a route, the place the quarry was making for;
  - stale: a place drawn at random from the search area, every place within (age - `staleAfter`) x `searchWidening` travel days of the sighted place;
  - no sighting, or a factionless hunter: a place drawn from every place the hunters can reach.
  The draw is on the stream "search" at (hunting company id, tick, quarry id), so a company's members agree and the pick never depends on where the quarry truly is. Hunters decide only at places, so they ride on and draw again at the next one; drawing their own place means searching it for the day.
- Sightings: every sighting still renews the belief, but the chronicle only writes one that is news to the faction (`FactionBeliefs.IsNews`): a company it hadn't seen the day before, or saw somewhere else (another place, route or direction). At most one entry per faction and company per day. This quietens the daily repeats ticket 09 left.
- Scenario: Mordor now has two Black Riders, riding together as "The Black Riders" from Hobbiton, each hunting Frodo with `staleAfter` 2 and `searchWidening` 1 (perception 7; ticket 19 reviews the cast, ticket 20 the numbers). Mordor has no starting belief, so they search from Hobbiton. In the golden run they sight the hobbits on the road on the first day, ride to Frogmorton, lose them, and start searching around it on 27 September.
- Chronicle: the riders' movements use the existing departure and arrival templates, known to Mordor and to any faction that sighted them that day (ticket 09's rule).
- Seams under test: `ScenarioFile.Load` (`HuntGoalFileTests`), `Run` on a tree-shaped hunt map (`HuntTests`: fresh at a place and on a route, stale search bounded by the widening radius, no sighting giving the same moves wherever the quarry is and finding it only by chance, chronicle knowledge), `Run`'s chronicle for repeated sightings (`DetectionTests`), and the milestone scenario with its golden run (`BlackRidersTests`, `RoadToRivendellTests`).
