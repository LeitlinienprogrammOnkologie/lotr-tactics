# 05: Main factions

**Part:** 5A

**What to build:** A character names their main faction (P5; spec, "Main factions, regions and edge places"; ADR-0008, amended).

**Blocked by:** 04

**Status:** done

- [x] A scenario uses characters' `faction` or factions' `members` throughout. Both in one scenario is a load error naming the field.
- [x] A faction's members are then in the scenario's order of characters, and everything that reads them works as before.
- [x] An unknown faction, and a faction's leader or line of succession naming someone of another faction, are load errors.
- [x] The invented test world gains characters who name their factions. Its golden run is regenerated only if this changes it, and the change is reviewed.
- [x] The Done section answers the Wheel of Time check in a line or two (ADR-0008, amended).
- [x] The slices' golden runs, target shares and speed checks, and the browser's golden-run check, pass unchanged.

**Done (agent), 3 December 2026:**

- **The data.** A character may have `"faction": "faction-id"`, and a faction's `members` is now optional (`ScenarioFile.MainFactions.cs`). With `faction`, a faction's members are the characters who name it, in the scenario's order of characters, so across the listed files. A character who names none is factionless. With `members` nothing changed, order and messages included. `Faction.Members` is built once at load, and every reader of it is untouched.
- **What counts as using a form.** Any `members` does, even an empty one, and any `faction`. Where no one uses either, every faction is memberless and everyone factionless, so a world of armies alone needn't write `members: []`.
- **Errors.** `characters[0].faction is given, and so is factions[1].members, but a scenario uses one or the other throughout.` Each place names its listed file, if it's in one. `characters[1].faction names 'x', which is not one of the scenario's factions.` `factions[2].members is needed, because factions[0] has its own.` The last one keeps a forgotten `members` an error, as it was. A leader or line of succession naming someone of another faction, and a disposition of their own on a character in a faction, were errors already and read the new form.
- **The Ember War** is converted whole: its seven people in a faction name theirs, and Pell names none. The members come out as they were listed, so nothing could move. Its golden run is unchanged.
- **Nothing in a run reads the order of a faction's members** today, only whether someone is one. So each golden run, the slices' too, plays the same with its scenario written the other way, and a test keeps that so.
- **Wheel of Time check**: it survives. An Aes Sedai of Andor names the White Tower or Andor as her main faction, and the other membership can be a field of its own later. A main faction that changes during a run, as when a faction splits, is still to come and would be the run's, not the data's.
- **Tests.** `Factions/MainFactionTests` (19): the members' order, factionless characters, a faction in another listed file, every golden run written the other way, and the errors. One case each in `EmberWarTests` and `ScenarioFolderTests`. The old form stays covered by the slices and by every other test scenario.
- **Docs.** design.md §5 (Factions and sides), and the format in `ScenarioFile.cs` and `ScenarioFile.MainFactions.cs`. The glossary had **Main faction** already.
- **Merge.** Merged `m5-one-world` with ticket 01, without conflicts. The generated world lists its factions' `members`, and I left it so.
- **Checks.** After the merge: Release build with 0 warnings. `dotnet test`: 2,046 passed, none skipped or failed, the target shares and speed checks among them. `baseline/compare-slices.sh` with 100 seeds and batches of 1,000: 900 runs and 9 batches, none differ. In `web/`: typecheck clean, `npm test` 46 passed, `npm run golden` 8 of 8, `npm run smoke` 43 checks ok.
- **For later tickets:**
  - 07 to 10, 14 and 18: a new character in the Ember War names their `faction`. A `members` on one of its factions is a load error.
  - 25: write `faction` on each character and no `members`. The order of a faction's members is that of the character files in `files`.
