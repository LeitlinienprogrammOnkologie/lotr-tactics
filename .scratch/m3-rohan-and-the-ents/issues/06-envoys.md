# 06: Envoys

**What to build:** The goal vocabulary gains **sway a faction** (spec, "Envoys"). An envoy makes for wherever that faction's leader is, scored like a goal to reach that place. Each day an active envoy is at the leader's place, they make one persuasion contest:

- against the best persuasion among active characters there who are on the side opposed to the envoy
- or, with no such rival, against the faction's **resistance** from scenario data

A win moves the faction toward the envoy's side by `sway.envoyShift`. A faction with no leader, or a fixed one, can't be reached by envoys. A neutral envoy makes no contest.

**Blocked by:** 01, 03

**Status:** ready-for-agent

- [ ] A character or company can hold a `swayFaction` goal with a weight. Loading fails with an error naming the field for an unknown faction or a fixed one.
- [ ] A faction's optional `resistance` (1–10, like a rating) loads, with a default when it's absent. `sway.envoyShift` loads with a default.
- [ ] An envoy travels toward the faction's leader and follows the leader if they move. A leaderless faction's sway goal scores nothing.
- [ ] Contests go through the keyed random source with stable keys (envoy, faction, day) and the scenario's contest curve. Envoys contest in a fixed order.
- [ ] Tested over a range of seeds with extreme ratings:
  - an envoy far more persuasive than the resistance moves a neutral faction across +60
  - a rival of the other side present is contested instead of the resistance, and a stronger rival blocks the sway
  - a subdued envoy makes no contest
  - two envoys of one side each contest
- [ ] Contests are not chronicle entries. The change of side they lead to is.
- [ ] A scenario with no envoys plays exactly as before, and milestones 1 and 2's goldens are unchanged.
- [ ] The glossary defines **resistance** and sharpens **envoy** and **sway**. Design §7 lists the goal, §8 describes the contest, and §16 has the starting values.

## Comments
