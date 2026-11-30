# 08: Batch runs and the speed check

**What to build:** A batch mode in the CLI that runs a scenario across a range of seeds and reports how often each anchor fired and how the runs ended. It's the tool for tuning anchor probabilities, goal weights and the fate budget (design §12).

**Blocked by:** 06

**Status:** ready-for-agent

- [ ] The batch report lists each anchor's firing rate and the share of runs ending on each ending or end condition.
- [ ] The same seed range always gives the same report. Any parallelism runs whole runs outside the core, and results are combined in seed order.
- [ ] An exit-check test verifies that 1,000 runs finish in under a minute on the development machine (design §15). It uses the current scenario for now, and ticket 20 runs it again on the milestone scenario.
