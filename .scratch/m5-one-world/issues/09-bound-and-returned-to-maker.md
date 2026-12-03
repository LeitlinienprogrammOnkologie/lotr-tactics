# 09: Bound, and returned to maker

**Part:** 5A

**What to build:** Destroying an item can take characters and armies with it, and its maker holding it again changes the war (spec, "Items"; design §5).

**Blocked by:** 07, 08

**Status:** done

- [x] **Bound**: on destruction, the bound characters are killed for good and the bound factions' armies lose the morale the data gives, with entries for each. An army whose morale breaks outside a battle does what the Done section records.
- [x] **Returned to maker**: the first time the maker holds it again, their faction's armies gain the strength and morale the data gives. While they hold it, the hope of every character on a side hostile to the maker's falls each day by the rate the data gives.
- [x] Hostility is read as it stands that day.
- [x] The invented test world gains a run in which such an item is destroyed and one in which it comes back to its maker. Its golden run is regenerated only if this changes it, and the change is reviewed.
- [x] The Done section answers the Wheel of Time check in a line or two (ADR-0008, amended).
- [x] The slices' golden runs, target shares and speed checks, and the browser's golden-run check, pass unchanged.

**Done (agent), 3 December 2026:**

- **Data.**
  - An item can name its `"maker": "character-id"`, with or without the effect that needs it.
  - `{ "kind": "bound", "characters": [...], "factions": [...], "moraleLoss": 60 }` names characters, factions or both, and `moraleLoss` goes with factions only. An item can have several, for factions that lose different amounts, but no one is bound to it twice.
  - `{ "kind": "returnedToMaker", "strengthBy": 200, "moraleBy": 10, "hopeDrainPerDay": 1 }` has at least one of the three, each more than 0, in the units of armies' strength and morale. The gain is per army.
  - Templates, each needed only by a scenario that uses it: `boundKilled` (`{character}`, `{item}`), `boundMoraleLost` (`{army}`, `{item}`), `returnedToMaker` (`{holder}`, `{item}`). A hope drain needs `gaveUp` too. Shapes are in `ScenarioFile.Bound.cs` and `ScenarioFile.Makers.cs`.
- **Errors.** `…effects[0].characters[1] names 'x', who is bound to the item already.` and the same for factions, `…moraleLoss is needed: how much morale each army of its factions loses.`, `…moraleLoss is only for a bound effect that names factions.`, `…effects[0] must name at least one character or faction.`, `items[0].maker is needed, because of items[0].effects[0]: name the character who made the item.`, `…effects[0] needs a "strengthBy", a "moraleBy" or a "hopeDrainPerDay".`, `… must be more than 0, but is …`, `templates.boundKilled is needed, because of items[0].effects[0].` and its like. An unknown character or faction fails as elsewhere.
- **Types.** `Item.Maker`, the item effects `Bound` and `ReturnedToMaker`, and `Run.ItemReturns` (`ItemReturn(Tick, Item, Maker)`). `Runs/BoundToItems` and `Runs/ReturnedItems` hold the rules. `EffectsOf<T>` in `ScenarioFile.Items.cs` finds items' effects of a kind with where each stands, and Worn, Lures and Pools use it now.
- **An army whose morale breaks outside a battle** stays where it is, marches as before, and retreats or routs only after the next round it fights. Armies break in battle alone (design §9), and it's what `adjustArmy` and the loss of a leader already did. `Army.Adjust` says so, and a test shows it.
- **Bound: rules.**
  - It's settled as soon as an anchor has destroyed the item. The characters die first, in the scenario's order of characters, then the armies lose morale in the order they stand, down to 0.
  - Those killed already or gone for good are left as they are, and captives die. No one is on the other side, so a companion takes up what they carried, but not one who dies with them.
  - A death is known to those who know the anchor fired and to the factions of those travelling with the character. An army's loss is known to the anchor's knowers and the army's faction. An army with no morale left gets no entry.
- **Returned to maker: rules.**
  - An item is back when its maker holds it, it has passed to them during the run, and they aren't killed. A maker who holds it from the start therefore gets nothing until they've lost it and hold it again.
  - Returns are settled just before the day's item effects and again after each firing anchor's effects. The gain comes once in a run for an item, to the armies then in the run of the faction the maker is in by then, with one entry, known to the maker's faction and those travelling with them.
  - The drain is one of the day's item effects. A maker who takes the item in an encounter drains hope that same day, and one an anchor gives it to from the next. It falls on every day they hold it, after a second return too. Both the maker's side and each character's are read that day, and so is hostility. It skips only the killed and those gone for good.
- **The Ember War.** Vosk the Kindler made the Cinder Lamp. Pell and the Cinderhorde are bound to it (5 morale), and back with Vosk it gives 250 men, 10 morale and 3 hope a day. Seed 1 is the run in which it's destroyed. Two variants in `EmberWarTests` use `EmberWar.With`. In one, Vosk is bound to the lamp too and falls with it. In the other the lamp is carried off to him instead of sunk: both his armies gain, everyone on the Crown's side loses hope daily, and the Marches, at peace with the horde since the bargain, lose none.
- **Expected files changed:** `the-ember-war.seed-1.txt`, regenerated with the CLI and read. It gains Pell's death and the two armies' losses on 14 Sowing 412. The disheartened Ashen Host then strikes a little weaker, so the Crown loses 33 and 9 men in the two fights at the Cinderwaste instead of 42 and 13, the horde 123 in the second instead of 121, and the figures that count those men and that morale move with them. Every event, its day, the verdict and the ending stay as they were. No slice's file changed: no slice uses the new kinds, and nothing draws a random number.
- **Wheel of Time check.** Both survive it: they know only an item, its maker, those bound to it, and hostility between sides, so a seal whose breaking brings someone down, or a thing of power back in the hands that made it, is data. Not covered are a bond between two characters, as a Warder's, where one's death strikes the other, and an item with several makers.
- **The viewer.** In `pacing.ts` a death with an item and an item back with its maker are turning points, and an army shaken with it is worth noticing. All three have the tone of danger.
- **Tests.** `Items/BoundTests` (8), `Items/BoundFileTests` (11), `Items/ReturnedToMakerTests` (8), `Items/ReturnedToMakerFileTests` (10), 3 more in `InventedWorld/EmberWarTests`, and 1 in `pacing.test.ts`.
- **Docs.** design.md §5 (the table's two rows and the rules under it) and GLOSSARY.md (Bound, and a new term, Maker).
- **Merge.** Merged `m5-one-world` at 628ba59 (tickets 01, 05, 10, 13 and 22). The only conflict was in `EmberWarTests`, where 10 and I added tests at the same place, and both are kept. The golden run merged by itself. I regenerated it all the same, it was identical, and I read it against both sides.
- **Checks**, after merging 10 (22 brought only documents). `dotnet build -c Release`: 0 warnings. `dotnet test -c Release`: 2,165 passed, 0 skipped, 0 failed, speed checks and target shares among them. `compare-slices.sh` with 100 seeds and batches of 1,000: 900 runs and 9 batches, none differ. In `web/`: typecheck clean, 47 tests pass, all 8 golden runs match, and all 43 smoke checks are ok.
- **For later tickets:**
  - 11: the aftermath has these effects as they are. A bound character's death counts for the ending rule and for successions like any other that day.
  - 18: the Ember War's items and templates grew, but its anchors didn't, so their indexes stand.
  - 27: the Ring needs `"maker"` Sauron, a `bound` with Sauron, the Nazgûl and Mordor, and a `returnedToMaker`. With `"hopeDrainPerDay": 1`, a character of hope 80 gives up 80 days after Sauron has the Ring. The drain reaches every hostile character at once, so the rate decides how long the Free Peoples last. If Sauron is a character who never moves, the Ring must reach him through an anchor or captors.
  - A character is bound by the data, not by holding the item. A holder who should die with it is named too, or the anchor kills them.
