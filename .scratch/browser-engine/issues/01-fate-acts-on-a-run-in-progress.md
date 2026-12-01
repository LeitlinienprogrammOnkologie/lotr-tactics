# 01: Fate acts on a run in progress

**What to build:** Fate can make a placement or a withdrawal on the current tick of a run that's already playing, as the viewer needs ([ADR-0004](../../../docs/adr/0004-deterministic-headless-core.md), amendment of December 2026). Today `Run.Start` takes every fate input up front and `FateAccount` checks them all at once. A live input joins the run's list of inputs, and that list replays the run exactly, so a run stays a pure function of (scenario, seed, fate inputs, engine version).

**Blocked by:** none

**Status:** ready-for-agent

- [ ] A run in progress takes a placement or a withdrawal on its current tick, before that tick is simulated. It takes effect from the start of that tick, exactly as an input given to `Run.Start` for that tick does.
- [ ] The run exposes its fate inputs: those it started with, then those made live, in the order they were made.
- [ ] **Replay property:** for any run played with live inputs, `Run.Complete(scenario, seed, run's inputs)` gives the same chronicle, the same Fate account (every placement's state, cost and settled-on tick) and the same ending. Tested over many seeds on both slice scenarios, with inputs made at varied ticks.
- [ ] A live input the run can't take is rejected with `FateException` and leaves the run unchanged: an unknown anchor, a shift of 0 or more than 100, a placement costing more than Fate's free points now, or a withdrawal with no placement standing on its anchor (including one whose placements were already spent). Since the free points are known exactly on the current tick, a live placement is checked against them, not against the worst case `FateAccount.Check` uses for inputs given up front.
- [ ] A live placement on an anchor that has already rolled is taken, but has no effect and costs nothing (`TooLate`), as design §3 says.
- [ ] Making an input on a run that's over throws `InvalidOperationException`, as `SimulateTick` does.
- [ ] The CLI, the golden runs, the target shares and the speed check are unchanged.

## Notes

- `Run`'s constructor and each tick call `Fate.MakeDue(Tick)`, so a live input on the current tick has to be made at once, not left for the next `MakeDue`.
- Every input accepted live is also accepted by `FateAccount.Check` when replayed: `Check` counts placements as standing and withdrawals as refunds, which never leaves fewer points free than the run really had. The replay test should confirm this.
- Several inputs on one tick keep the order they were made in. `FateAccount` sorts inputs by tick with a stable sort, so a replay keeps it too.
