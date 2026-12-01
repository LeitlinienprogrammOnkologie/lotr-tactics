# 02: Common incidents, anywhere

**What to build:** Incidents that can happen anywhere (spec, "Data", "Drawing"). The incidents file gains a `common` list. A common incident can be met at a place, on a route or both (`where`), optionally only on some route terrains (`terrain`) and by one side (`side`). When a company draws a hit, the pick is by weight from the place's unspent incidents plus the fitting common ones, or from the fitting common ones alone on a route. A common incident that happens goes on cooldown for `cooldown` days, run-wide. If nothing fits, nothing happens.

**Blocked by:** 01

**Status:** needs-triage

- [ ] A company on a route can meet a common incident that allows routes and its route's terrain, and not one limited to another terrain.
- [ ] The `side` filter keeps an incident to companies of that side.
- [ ] A common incident doesn't recur within its cooldown, and can recur after it.
- [ ] At a place, place incidents and common incidents are drawn together by weight.
- [ ] Nothing fitting means no entry and no effect.
- [ ] Load errors name the field: an unknown terrain, a bad `where` or `side`, or a negative cooldown or weight.
