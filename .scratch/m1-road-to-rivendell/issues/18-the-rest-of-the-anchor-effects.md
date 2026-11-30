# 18: The rest of the anchor effects

**What to build:** The anchor effects this milestone still lacks (design §4): changing a character's state, transferring or destroying an item, rewriting goals, adjusting a pool, and planting a belief, true or false. Shifting a disposition and adding or removing an army wait for milestone 2, along with swaying and armies.

**Blocked by:** 06, 14

**Status:** ready-for-agent

- [ ] Each effect works from scenario data and has a test.
- [ ] Planting a false belief makes the target faction act on it, for example by sending hunters the wrong way.
- [ ] An effect that can no longer apply, such as harming a character who's already dead, is skipped and noted in the chronicle. It doesn't cause an error.
