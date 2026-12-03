# 04: Scenarios in folders

**Part:** 5A

**What to build:** A scenario can be a folder whose `scenario.json` lists its other files in order (P4; spec, "Scenarios in folders"; design §2).

**Blocked by:** None, can start immediately

**Status:** done

- [x] Factions, characters, armies, items and anchors can each be split over several files, read as one scenario in the listed order.
- [x] An anchor file names its arc, and its anchors belong to it.
- [x] An id defined twice is a load error naming both files, and every load error names the file it's in.
- [x] The same folder loads in the browser from text, with no directory listing.
- [x] A single-file scenario loads as before.
- [x] The invented test world gains a folder form that plays the same to the byte as its single file. Its golden run is regenerated only if this changes it, and the change is reviewed.
- [x] The Done section answers the Wheel of Time check in a line or two (ADR-0008, amended).
- [x] The slices' golden runs, target shares and speed checks, and the browser's golden-run check, pass unchanged.

**Done (agent), 3 December 2026:**

- **The data.** `scenario.json` may have `"files": ["factions.json", "characters/hobbits.json", ...]`, paths relative to it, in order (`ScenarioFile.ListedFiles.cs`). A listed file is an object with any of `factions`, `characters`, `companies`, `items`, `places`, `armies` and `anchors`, each as in the scenario file, so it may mix them. Everything else (sides, templates, end conditions, settings, verdicts) stays in `scenario.json`, and in a listed file is an error as an unknown property. The scenario file's own lists, if it has any, come first, then each listed file's. A single-file scenario is the same thing with no `files`, read by the same code.
- **Arcs.** A file with `anchors` must have an `"arc"`: the arc's name as people read it, such as `"The road to Rivendell"`, not an id, since nothing refers to it and the panel shows it. Two files may name the same arc, and their anchors then belong together. `Anchor.Arc` holds it, and is null for anchors in the scenario file itself. Nothing in a run reads it.
- **Errors.** Where something is written is now asked of its list: `ScenarioList<T>` (a list that knows where each element came from) gives `characters[3]` in the scenario file and `characters/hobbits.json: characters[3]` in a listed one, with its index in that file. So an error reads `The scenario file '…/scenario.json' is not valid: characters/hobbits.json: characters[3].goals[0].place names 'x', …`, also where a template is needed `because of anchors/road.json: anchors[0].effects[0]`. A listed file that is missing or isn't valid JSON is named by its full path. New errors: `arcs/road.json: arc is needed, because the file has anchors.` and `files[1] names 'x', which files[0] names already.`
- **An id defined twice** names both: `people/west.json: characters[1].id must be present and unique, but is 'warden'. people/east.json: characters[0] has it already.` This covers factions, characters, companies, items, armies and anchors, an army with a company's id, and an army an anchor adds. A place listed twice names both as it did. The second sentence is there in a single file too, after the old message, which is otherwise the same to the byte (so are all others).
- **The browser.** `ScenarioFile.References(name, text)` gives the full paths of every file a scenario references, in the order they're read (calendar, map, listed files, incidents). `RunExports.References` exports it and `core.ts` fetches what it says, so the page no longer works out the calendar's and the incidents' paths itself. `scripts/core.ts` copies subfolders too, so a folder scenario in a fixture would be served.
- **The Ember War** stays one file, and tests split it, so there's no second copy to keep in step and later tickets change only the one. `EmberWarGoldenRunTests.TheWorldInAFolderPlaysTheGoldenRunToTheByte` writes it to disk with each list over two files and plays it through the command line. `ASliceScenarioSplitIntoAFolderIsTheSameScenario` shows that all four fixtures load to the same scenario but for the arcs. `npm run golden` plays the folder form through WebAssembly from text. Its golden run didn't change.
- **Wheel of Time check**: it survives. A saga of fifteen books is more files in the list, by people and by arc, and an arc is only a name. Two scenarios set in different ages could list the same file, though the spec defines a being anew in each.
- **Tests.** `Scenarios/ScenarioFolderTests` (35, every folder read from text): the listed order, arcs, an error in each kind of list, both files of an id defined twice, files that are missing, broken or listed twice, the scenario file's own lists, and what the reader is asked for. One of them reads the loader's source and fails if it writes `$"items[{i}]…"` itself, since that index would be wrong in a folder. `Scenarios/ScenarioFolder` is the helper (`Of`, `Split`, `Replace`, `WriteTo`).
  As a check that isn't kept, I made `TestScenario` split every scenario the tests load into a file for each list and took the file names out of the errors again: of the 1,552 tests outside the golden runs, CLI and numerics, all passed but the one that wants a single file.
- **Docs.** design.md §2 (data layout), GLOSSARY (**Arc**), `web/README.md`, and the format in `ScenarioFile.cs` and `ScenarioFile.ListedFiles.cs`.
- **Merge.** Merged `m5-one-world` with ticket 07. No text conflicts, but `CheckGaveUpTemplate` was new and wrote `characters[…]` itself. The compiler found one half of it and the test above the other.
- **Checks.** After the merge: Release build with 0 warnings. `dotnet test`: 1,935 passed, none skipped or failed, the target shares and speed checks among them. `baseline/compare-slices.sh` with 100 seeds and batches of 1,000: 900 runs and 9 batches, none differ. In `web/`: typecheck clean, `npm test` 44 passed, `npm run golden` 8 of 8 (the eighth is the folder), `npm run smoke` 43 checks ok.
- **For later tickets:**
  - 05 to 10, 13: in the loader, take the lists as `ScenarioList<…>` (not `List<…>` or `IReadOnlyList<…>`) where you need a place, and write `items.WhereIs(i)`, never `$"items[{i}]"`. A function that builds a new list from one ends in `data.As(made)`, which keeps the places. Check ids with `SeenIds.Add(id, where)`.
  - 05: a character's `faction` may name a faction in another file. The members come out in the whole scenario's order of characters, so of the listed files.
  - 13: `source`, `hinge` and `follows` are the anchor's own fields, and `follows` may name an anchor in another arc's file. `fate` stays in `scenario.json`.
  - 16, 17: group by `Anchor.Arc`. It's a name to show, and null is the one group of anchors with no arc.
  - 25 to 28: list the files in `data/scenarios/war-of-the-ring/scenario.json`. `scripts/core.ts` still copies only the fixtures, so 28 adds `data/`. The worker starts `/data/scenarios/<id>.json`, so a folder scenario is the id `war-of-the-ring/scenario` unless 28 changes that.
