# 20: Tune and close milestone 1

**What to build:** Batch runs tune the milestone scenario until the canonical outcome is the most common but not certain. Then the milestone closes on its exit checks (design §15).

**Blocked by:** 07, 08, 19

**Status:** ready-for-agent

- [ ] Target rates are agreed with the user before tuning, such as how often the Ring-bearer should reach Rivendell and how often the Ring should be lost.
- [ ] A batch report over at least 1,000 seeds meets the agreed targets. The final numbers and the reasoning behind them are recorded.
- [ ] Fate placements visibly move outcomes. A test shows, for example, that lowering the Ford of Bruinen anchor raises the rate at which the Ring is lost.
- [ ] The golden-run test pins the milestone scenario's chronicle for a fixed seed.
- [ ] The speed check passes: 1,000 milestone runs in under a minute.
- [ ] Every exit check is an automated test, and all of them pass.
