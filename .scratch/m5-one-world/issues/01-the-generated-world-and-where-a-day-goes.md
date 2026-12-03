# 01: The generated world, and where a day goes

**Part:** 5A

**What to build:** A seeded generator in the tests builds a world of a given size and length, the core counts its own work, and the cost of a day is known before anything is made faster (spec, "Cost"; design §15).

**Blocked by:** None, can start immediately

**Status:** ready-for-agent

- [ ] The generator builds a world from a seed, a size and a length: places, routes, factions on three sides, companies on the move and at home, and armies. Size 1 is about the planned world (150 places, 140 characters, 40 armies).
- [ ] The core counts its work deterministically: paths searched, pairs checked, anchors considered, and whatever else the profile shows matters. A run exposes the counts. They never depend on the machine or the clock.
- [ ] A test pins the counts for one fixed generated world, as a golden run pins a chronicle.
- [ ] A report gives time and counts at 1×, 2× and 4× size and at 1× and 4× length, with the growth of cost as an exponent.
- [ ] The Done section says where a day goes, with the share of each part, and which speed-ups ticket 02 should try first.
- [ ] The slices' golden runs, target shares and speed checks, and the browser's golden-run check, pass unchanged.
