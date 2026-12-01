# 03: Faction leaders and succession

**What to build:** A faction can name a leader and a line of succession in scenario data (spec, "Faction leaders"). The run exposes each faction's current leader. When the leader is killed or leaves Middle-earth, the next character in line who is alive and still in Middle-earth takes over, with a chronicle entry known to every faction. With no one left in line, the faction has no leader. A leader who is captured, dominated, corrupted or has given up stays the leader. This ticket doesn't make the leader do anything yet: the pull is ticket 04.

**Blocked by:** None (can start immediately)

**Status:** ready-for-agent

- [ ] A faction's optional `leader` and ordered `succession` load, and the run exposes the current leader.
- [ ] Bad data fails to load with an error naming the field: an unknown character, a leader or successor who isn't a member of the faction, a character named twice, or a succession with no leader.
- [ ] A killed leader is succeeded by the next living character in line who hasn't left Middle-earth, skipping those who have, with an entry from a new scenario template. The template is needed only when some faction has a leader.
- [ ] A captured, corrupted or given-up leader stays the leader, and so does a dominated one once ticket 05 lands. Tests show this for the states that exist now.
- [ ] A faction whose line runs out has no leader, and the run says so.
- [ ] A scenario with no leaders plays exactly as before. Milestones 1 and 2's goldens are unchanged.
- [ ] The glossary sharpens **leader** and defines **line of succession**, with _Avoid_ lists.

## Comments
