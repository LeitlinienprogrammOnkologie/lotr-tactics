# 06: Anchors: Strider joins the company at Bree

**What to build:** The anchor engine (design §4, ADR-0001) with its first anchor, end to end. An anchor has preconditions on the run's state, a base probability and effects. It rolls only when its preconditions hold, uses the keyed random source, and fires at most once. The first anchor is Strider waiting at Bree and joining the hobbits' company when they arrive.

**Blocked by:** 03

**Status:** ready-for-agent

- [ ] Anchors are scenario data. The engine knows nothing about Strider or Bree.
- [ ] Supported preconditions are characters being at a place, a date window, and another anchor having fired or not fired.
- [ ] The first effects are moving a character, and joining or leaving a company.
- [ ] A firing produces a chronicle entry from the anchor's template. A roll that doesn't fire produces nothing.
- [ ] Tests show that the anchor never rolls when its preconditions don't hold (the hobbits never reach Bree), that it fires at the expected rate across seeds when they do, and that the same seed always gives the same outcome.
