# 32: Sightings in the chronicle

**Part:** 5C

**What to build:** Two scenario settings decide which sightings the chronicle writes, so that the War of the Ring's is no longer flooded with friends seen again and again (ticket 25, "The sightings"). The user chose settings over a change of rule on 4 December 2026, and each setting's default keeps today's behaviour. Every sighting still sets its faction's beliefs, so a run plays the same whatever they say: only the chronicle's lines change.

**Blocked by:** 25

**Status:** ready-for-agent

- [ ] A scenario can say after how many days a sighting of a company that hasn't moved is news again. Left out, it's 1 day, as today.
- [ ] A scenario can say whether the chronicle writes sightings of every company, or only of those hostile to the faction that saw them. Left out, it writes every company, as today.
- [ ] The War of the Ring sets a week and hostile only.
- [ ] Runs play the same with the settings or without: a batch of the War with them and without gives the same results to the byte, and only the chronicle differs.
- [ ] The slices' output and every golden run are unchanged, and so are the browser's checks.
- [ ] Ticket 25's month is run again. If its chronicle no longer floods, 25's third box is ticked and it's closed, with the new counts.
- [ ] Design §16 and the spec's 5C "Decided during implementation" say so.
