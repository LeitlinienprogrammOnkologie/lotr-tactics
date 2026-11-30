# 07: Fate placements from the CLI

**What to build:** The player acts as Fate through CLI arguments (design §3). Each placement names an anchor, a shift up or down, and the tick it's made on. Placements are checked against the scenario's fate budget, and each costs in proportion to its shift. A placement can be withdrawn for a refund until its anchor rolls, and stays locked if the anchor never becomes possible.

**Blocked by:** 06

**Status:** done

- [x] The scenario sets the fate budget and the cost per 10 percentage points. A placement over budget is rejected with a clear message.
- [x] A placement made before its anchor rolls changes that roll's probability. One made after the roll has no effect.
- [x] Withdrawing a placement before its anchor rolls refunds it. The run summary shows the points spent, refunded and locked.
- [x] The same scenario, seed and placements always reproduce the same run, which a golden-run test with placements verifies.

## Comments

**Done (agent):**

- Data: the scenario's optional `"fate": { "budget": 12, "costPer10Points": 1 }` (`ScenarioFile.Fate.cs`). The budget is 0 or more and the cost more than 0, both decimals. Without `"fate"`, Fate has no points and every placement is rejected. `road-to-rivendell.json` now gives 12 points at 1 point per 10 percentage points.
- Core (`LotrTactics.Core.Placements`): `FateRules(Budget, CostPer10Points)` on `Scenario.Fate`; the inputs `Placement(Anchor, Shift, Tick)` and `Withdrawal(Anchor, Tick)`, both `FateInput`s; `Run.Start/Complete(scenario, seed, fate)`; and `Run.Fate`, a `FateAccount` with `Budget`, `Spent`, `Refunded`, `Locked`, `Free` and `Placements` (`PlacementRecord(Placement, Cost, State, SettledOn)`).
- Rules as built: a placement costs |shift| / 10 × cost per 10 points, so fractions of a point are fine. The shift is whole percentage points, 1 to 100 up or down, and the shifted probability is clamped to 0..1 (computed in decimal, so 0.85 − 10 is 0.75 exactly). An input on tick t takes effect at the start of t, so it applies to a roll on t. Several placements on one anchor add up, and a withdrawal takes back every placement standing on its anchor. A placement whose anchor has already rolled, or whose tick comes after the run ends, is `TooLate`: no effect, no cost (now in design §3).
- Budget: points are committed while a placement stands, spent when its anchor rolls, refunded (and placeable again) on withdrawal, and locked when the run ends first. `Run.Start` throws `FateException` for a placement on an unknown anchor, a shift of 0 or over 100, a tick before 0, a withdrawal with nothing standing, or a placement over budget on its tick, counting every withdrawal as a refund. If a withdrawal then comes after its anchor rolled, a placement counting on its points becomes `OverBudget` in the run: no effect, no cost.
- CLI: `run <scenario> [--seed n] [--place <anchor>:<shift>[@<tick>]]... [--withdraw <anchor>@<tick>]...`, such as `--place strider-joins-at-bree:-10@3`. The sign is required and the tick defaults to 0. Malformed values exit with 2 and the usage; inputs the scenario rejects exit with the new code 3 (`PlacementError`) and the reason. A run with placements prints a blank line and Fate's account after the chronicle: the budget, spent, refunded, locked and unused points, then one line per placement. Without placements the output is unchanged.
- Seams under test: `ScenarioFile.Load` (`FateDataTests`), `Run` with fate inputs on the test map (`PlacementTests`), and the CLI (`FateOptionTests`, and `FateGoldenRunTests` with the golden file `road-to-rivendell.seed-1.placements.txt`: a refund, a −10 that keeps Strider out at seed 1, and a placement after the run ended).
