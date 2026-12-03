# 03: Batches over several processes

**Part:** 5A

**What to build:** `batch --processes <n>` shares the seeds out over several processes of the CLI (P3; ADR-0004, amended).

**Blocked by:** None, can start immediately

**Status:** ready-for-agent

- [ ] The report is the same to the byte for 1, 2 and more processes, with and without Fate's placements. A test checks it.
- [ ] A failing process fails the batch, with its error and the seeds it had.
- [ ] The default is one process. The usage says so.
- [ ] The core gains no threads, and the banned calls stay banned.
- [ ] The slices' golden runs, target shares and speed checks, and the browser's golden-run check, pass unchanged.
