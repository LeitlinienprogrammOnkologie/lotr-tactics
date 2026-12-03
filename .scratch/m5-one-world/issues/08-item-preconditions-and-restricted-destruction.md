# 08: Item preconditions and restricted destruction

**Part:** 5A

**What to build:** Anchors can ask about items, and an item can be destroyed only where its data says (spec, "Items"; design §4, §5).

**Blocked by:** None, can start immediately

**Status:** done

- [x] Preconditions hold when an item has been destroyed, and when an item is held by a character or by someone on a side, each or its opposite.
- [x] An item with restricted destruction names one place. A `destroyItem` effect anywhere else is skipped and noted.
- [x] Each bad field fails to load with an error naming it.
- [x] The invented test world gains an item that can be destroyed at one place, and an anchor on its being destroyed. Its golden run is regenerated only if this changes it, and the change is reviewed.
- [x] The Done section answers the Wheel of Time check in a line or two (ADR-0008, amended).
- [x] The slices' golden runs, target shares and speed checks, and the browser's golden-run check, pass unchanged.

**Done (agent), 3 December 2026:**

- **Preconditions.** `{ "kind": "itemDestruction", "item": "item-id", "destroyed": true | false }` and `{ "kind": "heldBy", "item": "item-id", "character": "character-id" | "side": "side-id" | "neutral", "held": true | false }` (`ScenarioFile.ItemPreconditions.cs`). `heldBy` names either a character or a side, and `destroyed` and `held` must be given, as `hostile` must. Errors: `…item names 'x', which is not one of the scenario's items.`, `…destroyed is needed: true for destroyed, or false for not destroyed.`, `…held is needed: true for held, or false for not held.`, `… must name a character or a side.`, `… names both a character and a side, but must name only one.`, and an unknown character or side as elsewhere. A missing `item`, or a value of the wrong type, fails as JSON, naming it.
- **Restricted destruction** is a kind of item effect, since design §5, ADR-0005 and `ItemEffect` list it as one: `"effects": [ { "kind": "restrictedDestruction", "place": "place-id" } ]`, not the field `destroyedAt` that the notes suggested. An unknown place is a load error, and so is a second one on the same item: `items[0].effects[2] is a second restrictedDestruction, but an item can be destroyed at only one place.` It needs no template of its own, because a skip uses `effectSkipped`, which any scenario whose anchors have effects needs anyway.
- **Types.** `AnchorPrecondition`: `ItemDestroyed(Item, Destroyed)`, `ItemHeldBy(Item, Character, Held)` and `ItemHeldOnSide(Item, Side, Held)`. `ItemEffect`: `RestrictedDestruction(Place)`.
- **Rules.**
  - Each is read as it stands when the anchor is considered, so an anchor later in the same roll sees what an earlier one did. A side is the one the holder is on now, as in the `heldBy` end condition, and both now ask `ItemHolders.IsHeldOn`.
  - No one holds a destroyed item, so `"held": true` is false for it and `"held": false` is true. To ask that an item still exists and isn't held by someone, add an `itemDestruction` with `false`.
  - The holder counts whatever state they are in, killed too, as the end condition has it.
  - Where an item may be destroyed is checked in `ItemHolders.Destroy`, the one way an item is destroyed. The item is where its holder's company stands: on a route that's at no place, and a killed holder is nowhere. A captive's item is where they're held. `byForce` overrides a claim, never the place.
  - Effects apply in order, so an anchor can bring the holder to the place and then destroy the item. One that kills the holder first, with no one to take the item, can't destroy it any more.
- **The Ember War.** The cinder lamp, which the world has had since milestone 4, can now be destroyed only at Quillmere. I changed the lamp rather than add a second item because it's the one an anchor destroys, and "sunk in the deepest water" of the lake already said where. `quillmere-rises` also needs the lamp to be held on the ashen side, as its text has always said. A new anchor, `the-lamp-goes-out`, rolls once the lamp has been destroyed and raises Elder Wenna's hope by 20. Two controls in `EmberWarTests` use `EmberWar.With`: a lamp only the Cinderwaste can destroy outlasts the war, and a lamp that hardly drains leaves Pell neutral, so he isn't seized.
- **Expected files changed:** `the-ember-war.seed-1.txt` gains exactly one line, the new anchor's entry on 14 Sowing 412. Regenerated with the CLI and read. No slice's file changed: no slice uses the new kinds, and the rest of the change keeps what `IsHeldAsNamed`, `HeldBy` and the end condition did.
- **Wheel of Time check.** Both survive it: the preconditions ask about any item and any side, and fit seals that break or a horn in the wrong hands, and the restriction is optional and names only a place. Not covered is an item that can be destroyed only by a certain power or together with another item. That would be a capability (ADR-0008), or preconditions on both items in one anchor.
- **Tests.** `Runs/AnchorItemPreconditionTests` (6), `Items/ItemPreconditionFileTests` (13), `Items/RestrictedDestructionTests` (14, loading included) and 3 more in `InventedWorld/EmberWarTests`.
- **Docs.** design.md §4 (preconditions on items, the skip) and §5 (the table's row). Data shapes in `ScenarioFile.ItemPreconditions.cs` and `ScenarioFile.Items.cs`.
- **Merge.** Merged `m5-one-world` at 55a6c72 (ticket 07). The only conflict was the Ember War's golden run, regenerated and read: against 07's it gains my one line, and against mine it changes as 07 says.
- **Checks**, on the merged tree. `dotnet build -c Release`: 0 warnings. `dotnet test -c Release`: 1,931 passed, 0 skipped, 0 failed (36 of them new here), speed checks and target shares among them. `compare-slices.sh` with 100 seeds and batches of 1,000: 900 runs and 9 batches, none differ. In `web/`: typecheck clean, 44 tests pass, all 7 golden runs match, and all 43 smoke checks are ok.
- **For later tickets:**
  - 09: `bound` and `returnedToMaker` are further kinds beside `restrictedDestruction` in `ItemEffectData`, and `ItemEffect(...)` now gets the map. Bound runs where `AnchorEngine.Apply` has destroyed the item. `ItemHolders.IsHeldBy(item, maker)` says whether the maker holds it. Vosk the Kindler is the lamp's natural maker, and seed 1 destroys the lamp on tick 13, before the last battles at the Cinderwaste, so a morale loss for the Cinderhorde would change them.
  - 09, 10, 18: `the-lamp-goes-out` is the Ember War's sixth anchor, right after `quillmere-rises`, so indexes after it have moved by one.
  - 10: verdicts on an item are `itemDestruction` and `heldBy` as they are: the Ring destroyed, and the Ring held by `character` Sauron.
  - 27: the Ring names Sammath Naur's place. Gollum's anchor there must destroy the Ring before it kills its holder.
