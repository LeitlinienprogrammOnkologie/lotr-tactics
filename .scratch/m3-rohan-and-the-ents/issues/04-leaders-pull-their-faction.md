# 04: Leaders pull their faction

**What to build:** Each day a faction's leader pulls its disposition toward the side they're in play for, by a scenario rate, `sway.leaderPull` in a new `sway` section (spec, "Faction leaders"). An active leader pulls toward their own side. A corrupted leader pulls toward the side they switched to. A captured leader, a leader who gave up, a neutral leader and a faction with no leader pull nowhere. Fixed factions never move. The pull stops at ±100, and the side follows ticket 01's thresholds. The dominated leader's pull comes with domination in ticket 05.

**Blocked by:** 01, 03

**Status:** ready-for-agent

- [ ] A scenario's `sway` section loads, with `leaderPull` as a number of disposition points a day, 0 or more. A default is used when it's absent.
- [ ] Each kind of pull is tested through the run:
  - an active good leader brings a drifted faction back
  - a corrupted leader drags their faction toward the side they switched to, until it changes side
  - captured, given-up and neutral leaders, a faction with no leader and a fixed faction don't move
- [ ] The pull happens at a fixed point at the end of the day, before the side is read for anchor preconditions and the ending rule. Design §5 says where.
- [ ] A scenario with no leaders plays exactly as before, and milestones 1 and 2's goldens are unchanged.
- [ ] The glossary defines **pull**. Design §5 describes the pull, and §16 its starting value.

## Comments
