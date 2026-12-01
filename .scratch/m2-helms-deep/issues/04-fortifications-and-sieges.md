# 04: Fortifications and sieges

**What to build:** Defending a fortified place is worth something. Armies of the owner's side at a place with fortifications take fewer casualties, by a factor that grows with the fortifications. So a battle at a fortified place lasts several days, and the chronicle calls it a siege (spec, "Battles"). A siege isn't a separate mechanism: it's a battle at a fortified place.

**Blocked by:** 02

**Status:** done

- [x] The defenders, meaning armies of the place owner's side, lose fewer troops a round the higher the place's fortifications. The fortifications factor is read from the `battles` section.
- [x] The same two armies hold out longer at a fortified place than at an open one, over a range of seeds, and a strong enough fortress lets a smaller army beat a larger one.
- [x] A battle that begins at a place with fortifications above zero gets a siege-begins chronicle entry instead of the battle-begins one.
- [x] Open places (fortifications 0) behave exactly as in ticket 02.

## Comments

**Done (agent):**

- Data shape: `battles.fortificationsFactor` (0 or more, default 0.5; `BattleRules.FortificationsFactor`, one line in `ScenarioFile.Battles`). Template `siegeBegins` (`{date} {place}`), needed only when the scenario has armies (or an anchor adds one) **and** some place has fortifications above 0 (`WithSiegeTemplate`), so scenarios without a fortified place need no new key. Design §16 has the row.
- Rule (`Runs/Battles.cs`, `Round`): the garrison side is the side of the place's owner **as it stands at the round** (from the run's `PlaceOwners`, passed to `Battles.OneTick`, so ticket 05's captures change who is protected); that side's inflicted casualties are divided by `1 + fortificationsFactor * fortifications` before the per-army share and noise. Morale loss follows from the smaller casualties. An unowned or neutral-owned place protects no one; an open place (fortifications 0) is exactly ticket 02. The same draws are taken, so nothing else moved.
- Chronicle: a battle that begins at a place with fortifications above 0 writes `siegeBegins` instead of `battleBegins`, whoever owns it (also an unowned fortified place). `battleEnds` and the rest are unchanged; the siege is still a `Battle` (no separate state), so ticket 11's "battle at a place" precondition covers sieges.
- `ArmyScenario` gained the `siegeBegins` template line (after `battleBegins`); `BattleSection` is unchanged (siege tests pass their own `battles` JSON).
- For ticket 03: `SiegeTests` measures holding out by the battle's length (`battleEnds` days) and winning by `armyDestroyed`; with break and rout thresholds these may need to measure the length until the losing side breaks rather than is destroyed.
- Seams under test: loading JSON and `Run.Start`/`SimulateTick`/`Run.Complete` (`Battles/SiegeTests`, `Battles/SiegeFileTests`). The golden runs, target shares and speed check are unchanged; the whole suite passes (870, 4 skipped for missing map layers).
