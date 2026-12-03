# 15: What taking points back costs

**Part:** 5B

**What to build:** A withdrawal returns everything on the day the points were placed, and half afterwards (spec, "Rules"; design §3).

**Blocked by:** 14

**Status:** ready-for-agent

- [ ] Points placed that day come back in full. Of the rest the withdrawal takes back, half comes back, rounded down over all of them together, so a single point is lost and two return one.
- [ ] The account says what was lost, and the CLI's closing account shows it.
- [ ] Points on a hinge that never rolls stay locked, as now.
- [ ] With the percentage price, a withdrawal refunds in full as before.
- [ ] The slices' golden runs, target shares and speed checks, and the browser's golden-run check, pass unchanged.
