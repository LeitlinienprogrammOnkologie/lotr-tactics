# 03: A company travels to its destination

**What to build:** A small hand-written map, a handful of places from Hobbiton to Bree joined by routes with travel days, and a company of the four hobbits with a "reach a place" goal. Each tick the company makes progress along routes towards its goal, and the chronicle reports departures and arrivals. A new end condition fires when a named character reaches a named place.

**Blocked by:** 02

**Status:** done

- [x] The map is a shared data file of places and routes that the scenario references. Routes carry travel days, terrain and danger, even though only travel days are used so far.
- [x] A company moves as one along routes, spending each route's travel days, and is between places while on a route.
- [x] The company's goal comes from the scenario's weighted goal list. The first version of the utility AI picks the action that best serves it (design §7).
- [x] The chronicle has dated departure and arrival entries from templates.
- [x] An end condition "character X reaches place Y" ends the run, and the golden run is updated.

## Comments

**Done (agent):**

- Map: `data/maps/hobbiton-to-bree.json`, hand-drawn with 8 places and 10 routes, which ticket 04 replaces. `"places": [ { id, name } ]` and `"routes": [ { id, "between": [a, b], travelDays, terrain, danger } ]`. Routes go both ways. Travel days may be fractions and must be more than 0, terrain is any name the map chooses, and danger is a number from 0 up. The scenario references the map by a path relative to itself (`"map"`, optional). `MapFile.Load` loads one on its own.
- Scenario: `characters [ { id, name, goals: [ { "kind": "reachPlace", place, weight } ] } ]`, `companies [ { id, name, members, at } ]`, templates `departure` (`{date} {company} {from} {to}`) and `arrival` (`{date} {company} {place}`), needed once there are companies, and the end condition `{ "kind": "reaches", id, character, place, template }` with slots `{date} {character} {place}`. Every character is in exactly one company; a character travelling alone is a company of one.
- Travel: a company has one day of travel per tick. On a route it carries on until it arrives; at a place it decides, and what is left of the day goes on the next route, so it can pass through a place within a tick. `Run.Companies` holds each company's `Position`: `AtPlace(place)` or `OnRoute(route, from, to, daysTravelled)`.
- Decisions: goals belong to characters, as design §7 says. A company scores staying and each route from its place by the sum of its members' weighted goals, and takes the best, with ties going to staying and then to routes in map order. A "reach a place" goal scores 1 / (1 + travel days to the goal after the action). Staying away from the goal costs a day. In the scenario only Frodo has a goal (reach Bree); the other three follow.
- "Reaches" holds when the character's company is at the place at the end of the tick, or arrived there during it.
- Seams under test: `ScenarioFile.Load`/`MapFile.Load` (data and validation), `Run` (travel, decisions, end condition) and the golden run with the CLI. The golden run now goes along the road and ends on 27 September 3018 when Frodo reaches Bree; ticket 05 calibrates the dates.
