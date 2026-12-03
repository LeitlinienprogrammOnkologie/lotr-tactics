# 14: Points on a hinge

**Part:** 5B

**What to build:** Placements move a hinge's odds, up to the limit, and early ones count for more (spec, "Rules"; ADR-0010).

**Blocked by:** 13

**Status:** ready-for-agent

- [ ] A placement is a whole number of points, for or against. Placing on an anchor that isn't a hinge is refused with the reason, and so is going past the limit.
- [ ] The limit counts points placed, before the bonus. Points for and against never stand on one hinge together (P9).
- [ ] Each placement counts the early factor if it has stood for the early days when the hinge rolls. The odds are multiplied by `perPoint` to the power of the summed strengths.
- [ ] Strength is worked out as one product in one place, so a weight of fate can join it.
- [ ] Powers use the core's own exponentials and logarithms, and a test plays the same placements natively and in WebAssembly.
- [ ] Worked examples pin ADR-0010's numbers: 2%, 50%, 80% and 99% with points for and against, early and late.
- [ ] The slices' golden runs, target shares and speed checks, and the browser's golden-run check, pass unchanged.
