# 06: Army leaders

**What to build:** Named leaders matter in battle (spec, "World model additions" and "Battles"). An army can have a leader character, who marches with the army instead of in a company. In a battle, each side's effective strength is raised by the best leadership among its leaders and the active characters of that side at the place. An army whose leader is killed, subdued or gives up loses a set amount of morale and goes on leaderless.

**Blocked by:** 02

**Status:** ready-for-agent

- [ ] A scenario can name a character as an army's leader. Loading fails, naming the field, if the character doesn't exist, belongs to another faction's side, or leads two armies.
- [ ] The leader is at the army's place and marches with it, and isn't in any company while leading.
- [ ] A side whose leaders or active characters present have higher leadership does better in battle than the same armies without them, over a range of seeds. The leadership bonus is read from the `battles` section.
- [ ] When a leader is killed, subdued or gives up, by an anchor or otherwise, the army loses the leaderless morale amount from the `battles` section and goes on without a leader. The chronicle notes it.
