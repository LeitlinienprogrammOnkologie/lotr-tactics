# 13: Captors take items, and the Ring can be lost

**What to build:** Items with holders (design §5). When a holder is subdued or killed, the winning side takes what they carried. The One Ring appears as plain scenario data held by Frodo, with no effects yet. A new end condition fires when it's held by the enemy side. Hunt goals can now target an item and follow whoever holds it.

**Blocked by:** 12

**Status:** done

- [x] Items and holders are generic, and the Ring is defined only in the scenario.
- [x] A subdued or killed holder's items pass to a member of the capturing company, and the chronicle records the transfer.
- [x] The end condition "item held by a character of side S" ends the run. That's how the Ring is lost to the enemy.
- [x] The Nazgûl's hunt goal targets the Ring and follows its holder through Mordor's beliefs.

## Comments

**Done (agent):**

- Data: scenario `"items": [ { id, name, holder, effects? } ]`. `effects` is a list of `{ "kind": ... }` with no kinds yet (14-16 add them); any effect is a load error until then. A scenario with items needs `templates.itemTaken` (`{date} {holder} {item} {character}`: new holder, item, the one it was taken from). End condition `{ "kind": "heldBy", id, item, side: good|evil|neutral, template }` (`{date} {holder} {item}`). A hunt goal names either `"character"` or `"item"`. A faction can start out believing who holds an item: `"beliefs": { "holders": [ { item, holder } ] }`, true or false.
- Core: `Items.Item(Id, Name, Holder, Effects)` with `ItemEffect` (abstract, no kinds yet), `ItemTransfer(Tick, Item, From, To)`, `ItemHolding(Item, Holder)`; `Scenario.Items`/`Item(id)`; `HeldByEndCondition`; `HuntItemGoal`; `Faction.BelievedHolders`; `Knowledge.HolderBelief(Holder, Tick, Date)` and `FactionBeliefs.WhoHolds`/`LearnHolder`/`Holders`. Run: `HolderOf(item)`, `ItemTransfers`. Every change of hands goes through one internal path, `ItemHolders.Transfer`.
- Captors take items: once an encounter's changes are applied, each subdued or killed character's items pass to the first active member, in company order, of the company that overcame them (`StateChange.By`) who is on the side opposing theirs. If there is none (that company was itself overcome in the same encounter), the items stay with their holder; a subdued holder then walks free with them. The transfer entry follows the change of state and is known to the encounter's factions, which then believe the new holder holds it.
- Holder beliefs: a faction knows what its own members hold at the start, adds the scenario's starting beliefs, and learns of every transfer it knows about.
- Item hunt: the hunters follow whoever their faction believes holds the item, exactly as a hunt for that character would (same draws), search everywhere with no holder belief (draws keyed by the item), and rest (score every action 0) while the faction believes one of its own holds it.
- The end condition holds when the holder's current side (`Run.SideOf`, so a corrupted holder counts for the side they joined) is the named side at the end of a tick; its closing entry is known to every faction.
- Milestone: `one-ring` held by Frodo with no effects; Mordor starts believing Frodo holds it; the riders hunt the Ring; `ring-lost` (heldBy evil) sits between reaching Bree and the date ending. Golden runs are unchanged (the item hunt for Frodo draws as the character hunt did). Over 1,000 seeds: Bree 66.9%, Ring lost 30.7%, out of time 2.4% (before, a captured Frodo could escape and still reach Bree: 79%). Ticket 20 should tune this.
- Seams under test: `ScenarioFile.Load` (`ItemFileTests`, `ItemHuntGoalFileTests`, `HeldByEndConditionTests`), `Run` on `EncounterScenario` with items (`CaptorsTakeItemsTests`, `HolderBeliefTests`, `HeldByEndConditionTests`), `Run` on `HuntScenario` with an item hunt (`ItemHuntTests`), and the milestone scenario (`OneRingTests`, `BlackRidersTests`, golden runs). `StriderAtBreeTests` now counts every ending but reaching Bree as never coming there.
