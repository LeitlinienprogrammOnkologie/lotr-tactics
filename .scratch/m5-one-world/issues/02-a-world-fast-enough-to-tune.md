# 02: A world fast enough to tune

**Part:** 5A

**What to build:** 1,000 half-year runs of the size 1 generated world take at most 50 times the reference batch, the road to Rivendell's 1,000 runs timed just before it, in one process (P2).

**Blocked by:** 01

**Status:** ready-for-agent

- [ ] Each speed-up is its own commit, keeps every golden run and the generated world's chronicle to the byte, and lowers a work count as well as the time.
- [ ] A test checks the target as a multiple of the reference batch. It's a check of its own, so the suite's other tests don't slow it.
- [ ] The report of ticket 01 is run again, and the exponents before and after are in the Done section.
- [ ] If the target can't be met, the ticket stops with what was tried and the numbers, and the user chooses between a smaller world and a slower tuning loop. The target isn't loosened without them.
- [ ] The slices' golden runs, target shares and speed checks, and the browser's golden-run check, pass unchanged.
