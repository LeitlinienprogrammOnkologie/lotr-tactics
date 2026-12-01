# 01: Fate acts on a run in progress

**What to build:** Fate can make a placement or a withdrawal on the current tick of a run that's already playing, as the viewer needs ([ADR-0004](../../../docs/adr/0004-deterministic-headless-core.md), amendment of December 2026). Today `Run.Start` takes every fate input up front and `FateAccount` checks them all at once. A live input joins the run's list of inputs, and that list replays the run exactly, so a run stays a pure function of (scenario, seed, fate inputs, engine version).

**Blocked by:** none

**Status:** done

- [x] A run in progress takes a placement or a withdrawal on its current tick, before that tick is simulated. It takes effect from the start of that tick, exactly as an input given to `Run.Start` for that tick does.
- [x] The run exposes its fate inputs: those it started with, then those made live, in the order they were made.
- [x] **Replay property:** for any run played with live inputs, `Run.Complete(scenario, seed, run's inputs)` gives the same chronicle, the same Fate account (every placement's state, cost and settled-on tick) and the same ending. Tested over many seeds on both slice scenarios, with inputs made at varied ticks.
- [x] A live input the run can't take is rejected with `FateException` and leaves the run unchanged: an unknown anchor, a shift of 0 or more than 100, a placement costing more than Fate's free points now, or a withdrawal with no placement standing on its anchor (including one whose placements were already spent). A live placement is checked against the points free now, which are known exactly on the current tick. A live input is also rejected if the run's inputs with it would fail `FateAccount.Check`, so that they still replay the run.
- [x] A live placement on an anchor that has already rolled is taken, but has no effect and costs nothing (`TooLate`), as design §3 says. It must still fit in the free points, like any other placement, since a replay counts it as standing.
- [x] Making an input on a run that's over throws `InvalidOperationException`, as `SimulateTick` does.
- [x] The CLI, the golden runs, the target shares and the speed check are unchanged.

## Notes

- `Run`'s constructor and each tick call `Fate.MakeDue(Tick)`, so a live input on the current tick has to be made at once, not left for the next `MakeDue`.
- ~~Every input accepted live is also accepted by `FateAccount.Check` when replayed.~~ Wrong in two cases; see the comment below, which is how it was built.
- Several inputs on one tick keep the order they were made in. `FateAccount` sorts inputs by tick with a stable sort, so a replay keeps it too.

## Comments

**Done (agent):**

- API: `Run.Place(anchor, shift)` and `Run.Withdraw(anchor)` make an input on the current tick and return it, timestamped with that tick. `Run.FateInputs` lists the inputs the run started with, as given, then those made live, in the order they were made. `FateAccount` now keeps that list and takes the scenario instead of its `FateRules`, so it can check an input on its own. `FateAccount.MakeNow` inserts the input after every one already made and before any given for a later tick, and makes it at once, since `MakeDue` for this tick has already run.
- Checks, before anything changes: the same per-input checks as `Check` (anchor, shift 1 to 100), then the account as it stands now. A placement has to fit in `Free`, and a withdrawal needs a placement standing, so one whose placements were spent is rejected. A run that's over throws `InvalidOperationException`. The messages are the same as `Run.Start`'s.
- Decision: the note above is wrong in two cases. `Check` doesn't accept every input that was accepted live, so a live input is also rejected if the run's inputs with it would fail `Check`. Rejecting it this way keeps the replay exact. The first case: a live placement can take points that a placement given for a later tick still needs. Live, that later placement would just become `OverBudget`, but `Run.Start` rejects the list. The second case: a too-late live placement costs nothing in the run, but `Check` counts it as standing, so it uses budget for later inputs. The message names both inputs ("... cannot be taken, because Fate's inputs could not be replayed with it: ..."). Without this the replay property failed on both slice scenarios. Live placements that are too late are still taken, as design §3 says, but they have to fit in the free points like any other.
- Seams under test: `Run.Place`, `Run.Withdraw` and `Run.FateInputs` on the travel map (`PlacementTests`: too late versus taking effect from the start of the tick, refunds, the order of inputs, each rejection leaving the run unchanged, points free now rather than in the worst case, both replay cases, and a finished run). The replay property is tested through `Run.Complete(scenario, seed, run.FateInputs)` (`LiveFateReplayTests`): 60 seeds on each slice scenario, each run started with two placements, one of them for tick 6. Fate then tries placements and withdrawals on about one tick in four, picked by keyed draws, with rejected ones ignored. The test compares chronicle entries, placement records, account totals, anchor rolls, the ending and the last tick, and asserts that live and too-late inputs did occur.
- The CLI, golden runs, target shares and speed check are unchanged. Final suite: 1085 passed, 4 skipped (baseline 1066 passed, 4 skipped).

**Code review (agent):**

- Names: `FateAccount`'s two lists of inputs are `_inputsInOrderGiven` (what `Run.FateInputs` returns) and `_inputsByTick` (the order they are made in); they were `_given` and `_inputs`.
- One place builds a pending placement record (`FateAccount.Pending`), for inputs given up front and made live alike.
- `FateAccount.PlacementsOn(anchor)` gives the placements on one anchor, in the order Fate makes them (`PlacementTests`); the anchor panel's snapshot uses it.
- Two ticked criteria now say what was built (see "Decision" above): a live input is also rejected if the run's inputs with it would fail `Check`, and a too-late live placement costs nothing but must fit in the free points.
