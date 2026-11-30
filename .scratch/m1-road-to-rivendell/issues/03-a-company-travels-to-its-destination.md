# 03: A company travels to its destination

**What to build:** A small hand-written map, a handful of places from Hobbiton to Bree joined by routes with travel days, and a company of the four hobbits with a "reach a place" goal. Each tick the company makes progress along routes towards its goal, and the chronicle reports departures and arrivals. A new end condition fires when a named character reaches a named place.

**Blocked by:** 02

**Status:** ready-for-agent

- [ ] The map is a shared data file of places and routes that the scenario references. Routes carry travel days, terrain and danger, even though only travel days are used so far.
- [ ] A company moves as one along routes, spending each route's travel days, and is between places while on a route.
- [ ] The company's goal comes from the scenario's weighted goal list. The first version of the utility AI picks the action that best serves it (design §7).
- [ ] The chronicle has dated departure and arrival entries from templates.
- [ ] An end condition "character X reaches place Y" ends the run, and the golden run is updated.
