# 07: Fate placements from the CLI

**What to build:** The player acts as Fate through CLI arguments (design §3). Each placement names an anchor, a shift up or down, and the tick it's made on. Placements are checked against the scenario's fate budget, and each costs in proportion to its shift. A placement can be withdrawn for a refund until its anchor rolls, and stays locked if the anchor never becomes possible.

**Blocked by:** 06

**Status:** ready-for-agent

- [ ] The scenario sets the fate budget and the cost per 10 percentage points. A placement over budget is rejected with a clear message.
- [ ] A placement made before its anchor rolls changes that roll's probability. One made after the roll has no effect.
- [ ] Withdrawing a placement before its anchor rolls refunds it. The run summary shows the points spent, refunded and locked.
- [ ] The same scenario, seed and placements always reproduce the same run, which a golden-run test with placements verifies.
