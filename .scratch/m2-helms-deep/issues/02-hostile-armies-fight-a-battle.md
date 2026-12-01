# 02: Hostile armies fight a battle

**What to build:** Armies of opposite sides at the same place fight one round a day (spec, "Battles"; design §9). Each round, each side's casualties come from the other side's strength scaled by morale, times a casualty rate, with seeded noise. Losses reduce strength and cost morale in proportion to the share lost. An army brought to zero strength is destroyed. The chronicle gets an entry when a battle begins and one when it ends, giving its length in days and both sides' losses, known to every faction with an army at the place. The battle values live in a new `battles` section of the scenario data.

**Blocked by:** 01

**Status:** done

- [x] Two hostile armies at one place fight a round each tick until one side has no army there. Armies of the same side, or where one is neutral, don't fight.
- [x] A much stronger army destroys a much weaker one over a range of seeds, and both lose strength and morale.
- [x] The casualty rate, the noise and the morale lost per share of strength lost are read from the scenario's `battles` section. Bad values fail to load, naming the field.
- [x] The chronicle has a battle-begins entry and a battle-ends entry with the length in days and each side's losses. They are known to the factions with armies there and use the scenario's templates.
- [x] All draws go through the keyed random source with stable keys for armies, and the same seed gives the same battle.
- [x] A scenario with no armies plays exactly as before.

## Comments

**Done (agent):**

- Data shape (`ScenarioFile.Battles.cs`): optional `"battles": { "casualtyRate": 0.1, "noise": 0.2, "moraleLoss": 100 }`, each field optional (`casualtyRate` > 0, the others >= 0). `Core/Scenarios/BattleRules.cs` (shared with ticket 08's `armyDetectionBonus`, merged in) is a record of **init properties with defaults** (not positional), parsed by `ScenarioFile.Battles` from an all-optional `BattlesData`, so tickets 03, 04, 06 and 07 each add a property, a nullable `BattlesData` field and one validation line (`NotNegative` helps). Design §16 has the three rows.
- Templates (required when the scenario has armies, through ticket 01's `ArmyTemplate` helper in `WithBattleTemplates`): `battleBegins` (`{date} {place}`), `battleEnds` (`{date} {place} {days} {goodLosses} {evilLosses}`) and `armyDestroyed` (`{date} {army} {place}`). New slots `Days`, `GoodLosses`, `EvilLosses`. Losses are reported per side (good/evil), not per army. Ticket 04 adds `siegeBegins`; ticket 10 should widen `hasArmies` for anchor-added armies here too.
- Round rule (`Runs/Battles.cs`, `Battles.Round`): each side's effective strength is the sum of strength x morale/100 (`EffectiveStrength`, where ticket 06 adds leadership); a side loses enemy effective strength x casualtyRate, shared among its armies by strength, each army's share x max(0, 1 + noise x N(0,1)), rounded half away from zero, capped at its strength (ticket 04 divides the defenders' share by the fortifications factor here). Morale drops by moraleLoss x casualties/strength, floored at 0. Both sides' losses are settled against the armies as they stood before the round. Strength 0 means destroyed: removed from `Run.Armies` with an `armyDestroyed` entry. Neutral armies at the place neither fight nor are hurt, but their factions know of the battle.
- Battle lifecycle: `Battles` (run state, `Run._battles`) keeps the ongoing `Battle(Place, Rounds, GoodLosses, EvilLosses, Factions)` per place; `Battles.At(place)` is there for ticket 11's precondition. Each tick, places in map order: a place with armies of both sides fights a round (beginning a battle if none), then the battle ends if one side has no army left; an ongoing battle whose place no longer has both sides (an army marched away) ends without a round. Ticket 03 should put retreats and routs after the round, before the end check. `Days` = rounds fought. Knowers of every battle entry = factions that had any army at the place during the battle (accumulated in `Battle.Factions`); ticket 07 adds factions of active characters.
- Tick order: `FightBattles()` runs after the sighting entries are written and before `SettleEncountersAndEscapes`, so battle entries follow movements and sightings. Randomness: stream `"battle casualties"`, key (army id, tick, 0); a test checks an unrelated army does not change a battle.
- Known gap left to ticket 03: with no break threshold, an army at morale 0 inflicts nothing but keeps standing, so a battle can stall until the date end condition.
- ADR-0006 records battles only at places, with armies passing on routes (a test covers it).
- Helper: `ArmyScenario.Json(..., battles:)` takes the whole `battles` object, braces included (ticket 08's convention); `ArmyScenario.BattleSection(casualtyRate, noise, moraleLoss)` builds one, and its templates now include the three battle templates after `armyArrival`. `ArmyMarchTests.ArmiesMarchInTheOrderTheScenarioListsThem` now only looks at the first four entries, since its two armies of opposite sides meet and fight.
- Seams under test: loading JSON and `Run.Start`/`SimulateTick`/`Run.Complete` (`Battles/BattleTests`, `Battles/BattleFileTests`). The golden runs, target shares and speed check are unchanged; after merging ticket 08 the whole suite passes (838, 4 skipped for missing map layers). Armies at one place also sight each other (ticket 08), so the exact-chronicle battle tests leave sighting entries out.
