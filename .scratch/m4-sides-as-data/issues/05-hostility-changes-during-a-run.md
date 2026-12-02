# 05: Hostility changes during a run

**What to build:** The run keeps the hostility between sides, starting from the scenario's, and an anchor can make two sides hostile or end their hostility (spec, "Sides and hostility"). Everything that reads hostility reads it as it is now, so allies can fall out, as Isengard and Mordor might, and enemies can make peace.

**Blocked by:** 04

**Status:** ready-for-agent

- [ ] A new anchor effect, `{ "kind": "setHostility", "sides": [a, b], "hostile": true | false }`, applies at once when its anchor fires, so a later anchor in the same roll sees it. Setting what already holds is skipped and noted.
- [ ] A new precondition holds when two sides are, or aren't, hostile, read as it stands when the anchor is considered.
- [ ] A change of hostility is a chronicle entry known to every faction, from the scenario templates `becomeHostile` and `makePeace`, with `{date}` and the two sides' names. The templates are needed only when the scenario can change hostility, and the error names the effect that needs them.
- [ ] A change made during the day takes effect everywhere at once, and one at the end of the day holds the next day, as a change of side does:
  - battles end when no two hostile sides remain at the place, or begin where newly hostile armies stand together
  - companions of newly hostile sides part at the end of the day
  - captives walk free when their captors' side stops being hostile to theirs
  - an army no longer fears an army of a side it made peace with
- [ ] ADR-0002's amendment on sides gains hostility as open to see.
- [ ] Load errors name the field for an unknown side, a side paired with itself, and a non-boolean `hostile`.
- [ ] Tests cover each consequence above, on the three-side helper.
- [ ] The golden runs, target shares and speed checks pass unchanged.
