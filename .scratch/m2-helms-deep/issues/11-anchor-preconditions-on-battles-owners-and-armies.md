# 11: Anchor preconditions on battles, owners and armies

**What to build:** Anchors can depend on the war (spec, "Anchors"). New preconditions: a battle is being fought at a place; a place is owned by a faction or a side; an army is at a place. They combine with the existing ones (who is where, date windows, anchors fired) in the same way.

**Blocked by:** 02, 05

**Status:** done

- [x] An anchor with a "battle at a place" precondition rolls on the first day a battle is fought there, and never if no battle is.
- [x] An anchor with a "place owned by" precondition rolls once the owner matches, whether it was the owner from the start or after a capture.
- [x] An anchor with an "army at a place" precondition rolls once that army is there, and never if the army has routed or been destroyed first.
- [x] Fate placements on such anchors work as on any other.
- [x] Bad precondition data fails to load, naming the field.

## Comments

**Done (agent):**

- Data shape (doc comment in `ScenarioFile.Anchors.cs`): `{ "kind": "battleAt", "place" }`, `{ "kind": "placeOwned", "place", "faction" | "side" }` (side `good`/`evil`/`neutral`, the owner's side now; exactly one of the two, parsed by `FactionOrSide`, shared with ticket 05's `ownedBy` end condition) and `{ "kind": "armyAt", "army", "place" }`. Records `BattleAt`, `PlaceOwned`, `ArmyAt` in `Anchors/AnchorPrecondition.cs`. `armyAt` may name a scenario army or one an anchor adds; since anchors are read before armies, that check is a later pass, `CheckArmyPreconditions` (`ScenarioFile.ArmyPreconditions.cs`, called in `Load` right after `CheckArmyEffects`). A `placeOwned` that already holds at the start is allowed (unlike the end condition): such an anchor rolls on the first day.
- Rule: `TickContext` now carries `Owners` and `Battles`; `AnchorEngine.Holds` checks `Battles.IsFoughtAt(place, tick)` (a battle going on there, or a round fought there this tick, even one that ended it, so a battle won in its first round still counts; a siege is a battle), `PlaceOwners.IsOwnedBy(place, faction, side)` (now also behind the `ownedBy` end condition) and an army in `Run.Armies` standing `AtPlace` there (a routed, destroyed or removed army is nowhere; a retreated one is on a route).
- Timing: these preconditions roll at the end of the day, after `FightBattles` and before `SettleCaptures` (`NeedsThere` is unchanged), so an anchor waiting on a capture rolls **the day after** it, and an army appears at a place for these anchors after the day's march. Combined with `atPlace` and considered while a company travels, `battleAt` sees the battle as it stood since the previous day (no round fought yet that day).
- Knowers: unchanged. The new preconditions name no characters, so they add no factions to `KnowersOf(Anchor)`; an anchor with only war preconditions and no character or army effects is known to every faction.
- For ticket 15: the Huorns can be `battleAt` the Hornburg (or `armyAt` the host at the coomb) with `notFired` guards; the dawn arrival can be `placeOwned` the Hornburg by Rohan's side plus a date window; an `armyAt` on the host never rolls once it has routed or been destroyed. Remember the capture lag of one day when chaining on `placeOwned`.
- Seams under test: loading JSON and `Run.Start`/`SimulateTick`/`Run.Complete` with fate placements (`Armies/ArmyAnchorPreconditionTests`, `Armies/ArmyAnchorPreconditionFileTests`). Design §4 lists the new preconditions and their timing. The golden runs, target shares and speed check are unchanged; the whole suite passes (973 after merging ticket 07, 4 skipped for missing map layers).
