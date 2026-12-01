# 07: Harm to places a faction cares about

**What to build:** A faction can list the places it cares about (spec, "Events"). At the end of each day, for each such place, each side that had an army standing there, fighting there or capturing it that day moves the faction away from that side by `sway.harmShift`. That's once per side per place per day. Fixed factions are untouched. Only harm counts.

**Blocked by:** 01

**Status:** ready-for-agent

- [ ] A faction's optional `cares` list of places loads. Loading fails with an error naming the field for a place not on the map. `sway.harmShift` loads with a default.
- [ ] Tested through the run:
  - an evil army holding a place a neutral faction cares about moves it toward good each day until it crosses +60
  - a battle there counts once a day for each side with an army in it
  - two armies of one side count once
  - a fixed faction doesn't move
  - an army passing through on a route doesn't count
- [ ] The harm is applied at a fixed point at the end of the day, alongside the leader's pull. Design §8 says in which order.
- [ ] A scenario with no cares plays exactly as before, and milestones 1 and 2's goldens are unchanged.
- [ ] The glossary defines **cares** (the places a faction cares about) with an _Avoid_ list. Design §8 describes the rule, and §16 its starting value.

## Comments
