# 13: The odds price and hinges

**Part:** 5B

**What to build:** A scenario can price Fate's points by odds and mark its hinges (spec, "Data"; ADR-0010; design §3, §4).

**Blocked by:** 04

**Status:** ready-for-agent

- [ ] `fate.odds` gives what a point multiplies the odds by, the limit, and the early days and factor. `fate.odds` and `fate.costPer10Points` together is a load error.
- [ ] An anchor may be a `hinge`, give its `source`, and name the anchor it `follows` (P10). With the odds price, every anchor needs a source, and a hinge at 0% or 100% is a load error.
- [ ] Nothing in a run reads `follows`.
- [ ] A scenario with the percentage price plays as before.
- [ ] The slices' golden runs, target shares and speed checks, and the browser's golden-run check, pass unchanged.
