# 11: A hunted company avoids danger

**What to build:** The hobbits' company weighs its goal against danger, using what its own faction believes about where the Nazgûl are. When riders are believed to be near the road, it prefers routes off the road even if they're slower, as the hobbits did through the Old Forest. Canonical choices are encouraged through goal weights and route preferences in the data (design §4, §7).

**Blocked by:** 10

**Status:** ready-for-agent

- [ ] The Free Peoples' faction gets sightings of the Nazgûl through the same detection contests.
- [ ] Route scoring includes the danger of the route itself and of hunters believed to be near it, with weights in scenario data.
- [ ] Route preferences in the scenario can lean the company towards canonical choices without forcing them.
- [ ] Tests show the company taking the road when no hunters are believed near, taking a detour when riders are believed to be on the road, and ignoring a belief once it has gone stale.
