# 05: Domination

**What to build:** A character can be **dominated**: subdued, held by a named character, the **dominator**, at the same place (spec, "Domination"). A scenario can start a character dominated. A dominated character:

- doesn't act, can't lead an army, and doesn't count for the ending rule
- stays where they are, leaving their company if it moves on
- makes no escape contest

They go free at the end of a day when their dominator isn't at the same place, or when an anchor's change-state effect makes them active. A dominated faction leader pulls their faction toward the dominator's side. This replaces design §5's use of "corrupted" for Théoden's state.

**Blocked by:** 04

**Status:** ready-for-agent

- [ ] A character can start dominated by a named character. Loading fails with an error naming the field if the dominator is unknown, isn't at the same place at the start, or is on the dominated character's own side.
- [ ] The run exposes a dominated character's state as subdued and names their dominator.
- [ ] A dominated character doesn't act and makes no escape contest. When their company moves on, they stay behind, alone.
- [ ] They go free when their dominator has left, has been killed, or has been taken away. The test moves the dominator by an anchor and by their own goals.
- [ ] They also go free through the existing change-state-to-active effect. Each freeing gets an entry from a new scenario template, known to the freed character's faction and the dominator's.
- [ ] A dominated faction leader pulls the faction toward the dominator's side at `sway.leaderPull`. A captured leader still pulls nowhere.
- [ ] A dominated army leader's army goes on leaderless with the usual morale loss.
- [ ] The CLI's state reporting and chronicle name the dominator where they name a captor.
- [ ] Milestones 1 and 2's goldens are unchanged.
- [ ] The glossary defines **dominated** and **dominator** with _Avoid_ lists (bewitched, enthralled, spellbound). Design §5's state table and its Théoden example now use domination.

## Comments
