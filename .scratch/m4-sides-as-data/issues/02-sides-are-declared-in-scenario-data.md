# 02: Sides are declared in scenario data

**What to build:** The engine's fixed `Side` enum (`Good | Evil | Neutral`) gives way to sides a scenario declares (spec, "Sides and hostility"; [ADR-0009](../../../docs/adr/0009-sides-are-scenario-data.md)). This is the large mechanical refactor. Each place that asked for "the other side" or "opposed" asks whether two sides are hostile, so later tickets can open the engine to more sides one concern at a time.

For now a scenario must declare **exactly two sides, hostile to each other**, and keep a single-number disposition, so behaviour stays exactly as it is. Tickets 03 to 07 lift that limit concern by concern.

**Blocked by:** 01

**Status:** ready-for-agent

- [ ] A scenario declares `sides` (each an `id` and a `name`) and `hostility` (pairs of side ids). Neutral is "on no side", not a declared side, and `neutral` can't be a side's id.
- [ ] Load errors name the field for: no sides, an unknown side id, a side hostile to itself, a pair named twice, and, for now, anything but two sides hostile to each other.
- [ ] Every side string in data becomes a side id: `onSide`, `ownedBy`, `heldBy` and incidents' `side` filter. The fixtures declare `good` and `evil`, and the tests' scenario helpers (`SwayScenario`, `ArmyScenario`, `EncounterScenario`, `EndingScenario`, `SideChangeScenario` and the rest) declare their sides.
- [ ] `Opposite()`, `Opposes()` and `Signed()` are gone. Their callers ask the run whether two sides are hostile, or which sides are hostile to one, in declaration order. That covers:
  - armies, battles, battle risk, captures and retreats
  - encounters, captives and companions parting
  - army leaders, wearing and signals
  - envoys and harm
  - the ending rule
- [ ] Templates that belong to a side move to the side: joining it (`sides[].templates.joins`, from `joinsGood`/`joinsEvil`) and winning (`sides[].templates.wins`, from `goodWins`/`evilWins`). The battle losses slots become `{losses:<side id>}`. Ending ids become `<side id>-wins`.
- [ ] The CLI prints a side by its name ("good side"), so `run` output is byte-identical.
- [ ] The whole suite passes with no expected file changed: the golden runs, target shares, speed checks and the browser's golden-run check. The tick-1 snapshot golden may change only where the snapshot names a side.
