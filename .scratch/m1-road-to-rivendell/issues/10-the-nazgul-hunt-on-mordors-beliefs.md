# 10: The Nazgûl hunt on Mordor's beliefs

**What to build:** The Nazgûl ride as one or more companies of the Mordor faction, with a goal to hunt the Ring-bearer. The utility AI moves them towards where Mordor believes their quarry is: the latest sighting, and a widening search as that belief goes stale (design §7). Targeting an item instead of a character comes with items in ticket 13.

**Blocked by:** 09

**Status:** ready-for-agent

- [ ] The hunt goal scores actions only from the hunting faction's beliefs, never from true positions. A test shows the Nazgûl failing to find a company Mordor has no sighting of, except by chance detection while searching.
- [ ] With a fresh sighting, the hunters head for it. With a stale one, they search the area around it.
- [ ] The chronicle reports the Nazgûl's movements. They're tagged as known only to Mordor unless someone else detects the riders.
