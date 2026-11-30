# 11: A hunted company avoids danger

**What to build:** The hobbits' company weighs its goal against danger, using what its own faction believes about where the Nazgûl are. When riders are believed to be near the road, it prefers routes off the road even if they're slower, as the hobbits did through the Old Forest. Canonical choices are encouraged through goal weights and route preferences in the data (design §4, §7).

**Blocked by:** 10

**Status:** done

- [x] The Free Peoples' faction gets sightings of the Nazgûl through the same detection contests.
- [x] Route scoring includes the danger of the route itself and of hunters believed to be near it, with weights in scenario data.
- [x] Route preferences in the scenario can lean the company towards canonical choices without forcing them.
- [x] Tests show the company taking the road when no hunters are believed near, taking a detour when riders are believed to be on the road, and ignoring a belief once it has gone stale.

## Comments

**Done (agent):**

- Data: a character takes an optional `caution` and optional `routePreferences` (shape in `src/LotrTactics.Core/Scenarios/ScenarioFile.Caution.cs`): `"caution": { "dangerWeight": 0.5, "hunters": { "factions": ["mordor"], "weight": 3, "staleAfter": 2 } }`, where both parts are optional but `hunters` needs all three of its fields, and `"routePreferences": [ { "route": "route-id", "factor": 0.5 } ]`. Weights and `staleAfter` are 0 or more, a factor is more than 0, each route is listed once, and the factions and routes must exist.
- Scoring: each member weighs routes in travel days (`Decisions/RouteCosts.cs`): the route's travel days times the member's preference factor for it (1 if none), plus `dangerWeight` times the route's danger, plus `hunters.weight` for each hunter believed near it. A hunter is a character of one of `hunters.factions` that the member's faction holds a sighting of, no more than `staleAfter` days old. Older sightings are ignored. A hunter believed at a place is near every route from it; one believed on a route is near that route only. Goals score actions as before, 1 / (1 + days to the goal after the action), but with the weighted days and the cheapest weighted way on (`Map.CostsTo`). With no caution and no preferences nothing changes, so the golden runs are unchanged.
- Hunters are read only from the member's faction's beliefs (ADR-0002). The Free Peoples get those beliefs through the same detection contests that give Mordor its sightings of the hobbits.
- A route preference only makes a route count as shorter or longer. Danger and believed hunters still weigh on top and can turn the company away, which is tested.
- The milestone scenario is unchanged. Ticket 19 sets Frodo's caution and the canonical route preferences; suggested values are in the hand-over notes.
- Seams under test: `ScenarioFile.Load` (`CautionFileTests`); `Run` on a fork map where a scout's sighting is the walkers' only source of belief (`CautionTests`: the road with no hunters believed near; a detour with a rider believed at a place on the road or on the road itself; the same sighting ignored once stale; a rider believed elsewhere, or of a faction that doesn't hunt the walker, ignored; route danger weighed; preferences leaning without forcing); and the milestone scenario (`FreePeoplesSightingsTests`).
- Known limit: a hunter sighted behind the company on its own road marks only that stretch, so it doesn't push the company off the road ahead. Canonical choices in the Shire need route preferences, or a later refinement in which hunters are expected to follow the road.
