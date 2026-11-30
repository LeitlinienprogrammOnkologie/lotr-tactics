# 16: The Ring's lure

**What to build:** The lure effect (design §5). Characters near the item feel a pull to take it, scaled by the item's power against their will, and it enters their utility AI as a goal to acquire the item. In this milestone the lure should rarely win, but it's the mechanism that later makes Boromir's breaking and Gollum's pursuit emerge.

**Blocked by:** 14

**Status:** ready-for-agent

- [ ] The lure's strength and range are item data.
- [ ] Characters nearby get an "acquire the item" goal weighted by the item's power against their will.
- [ ] An attempt to take the item from a companion is a contest, and the chronicle records it.
- [ ] A test with a strong lure and a companion with low will shows an attempt. With the scenario's default values, none happens in a typical run.
