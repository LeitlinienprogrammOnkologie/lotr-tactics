# 06: Regions and edge places

**Part:** 5A

**What to build:** A map can group its places into regions and mark edge places (P6; glossary, **Region** and **Edge place**).

**Blocked by:** None, can start immediately

**Status:** done

- [x] If a map declares regions, every place names exactly one, and a place with none or an unknown one is a load error.
- [x] No army can capture an edge place. Armies and companies stand there and march from it as at any place. A capture goal on one is a load error.
- [x] The map import recipe takes regions and edge places, and the import writes them.
- [x] The snapshot or the map the viewer reads carries both.
- [x] The invented test world gains regions and an edge place. Its golden run is regenerated only if this changes it, and the change is reviewed.
- [x] The Done section answers the Wheel of Time check in a line or two (ADR-0008, amended).
- [x] The slices' golden runs, target shares and speed checks, and the browser's golden-run check, pass unchanged.

**Done (agent), 3 December 2026:**

- **Data shape.** A map file may have `"regions": [ { "id", "name" } ]`, and a place `"region": "region-id"` and `"edge": true` (false if left out). An empty `regions` declares none. Errors, as the map file's: `places[3].region must be present, because the map declares regions.`, `places[3].region names 'moors', which is not one of the map's regions ('vale', 'fells').`, `places[3].region names 'fells', but the map declares no regions.`, and `regions[1].id must be present and unique, but is 'vale'.`. A region with no places is allowed. An edge place names its region like any other.
- **Types.** `Place` gains `Region` (null without regions) and `Edge`, both with defaults, `Region(Id, Name)` is new, and `Map` gains `Regions` and an optional constructor parameter for them. Nothing in a run reads regions yet.
- **Edge places in play.** `Captures.OneTick` skips an edge place, so it keeps the owner the scenario gives it, and an unowned one never gains one. Nothing else treats it differently: armies and companies stand there, fight there, besiege and march as anywhere, and harm to one a faction cares about still counts.
- **Capture goals.** Refused where every goal is read (`CapturablePlaceOn`, called from `ToGoal`), so armies, characters, an army an anchor adds and goals an anchor rewrites are all covered: `armies[0].goals[2].place names 'brookend', an edge place, which no army can capture.` This comes before the check on a place the striver's own side owns. Reach, hold and protect goals on one load.
- **Left as they were, since the ticket doesn't say:** an `ownedBy` end condition or a `placeOwned` precondition may name an edge place. With `side`, its owner's change of side can still make it true. With `faction`, it never changes. `batch` lists an edge place in its table of captures, always with 0.
- **Import.** A recipe takes `regions`, and `region` and `edge` on a place, and the import writes each only when it's there, so the slices' committed maps come out the same. A place missing its region fails the import with the map's own message, and nothing is written.
- **Viewer.** The page reads the map file itself, so the snapshot is unchanged. `mapData` now gives `MapData.regions`, and `region` and `edge` on each `MapPlace`. Nothing draws them yet (ticket 28).
- **The Ember War.** The Vell country has five regions, and an eighth place, the Saltern Isles, as its edge place: four days by sea from Vellhaven, in a region of its own, owned by no one. I added a place rather than mark an old one, because every old one is inside the theatre and Sorrin Keep is captured at some seeds. **The golden run didn't change**, so it wasn't regenerated: the isles are a dead end that no one has a goal at, out of detection's reach. I compared `run` at seeds 1 to 200 with the baseline's, byte for byte, and none differ. `batch` over 1,000 runs differs only by the isles' row in the captures table.
- **Tests.** `Scenarios/MapFileTests` (loading regions, each error), `Battles/EdgePlaceTests` (no army takes one, owned or not; armies and a company march from one; a battle there leaves the winner with nothing), `Armies/ArmyGoalFileTests` (hold and protect load; each way to a capture goal fails, and the same JSON loads while the place is ordinary), `MapImport/MapImportTests`, `InventedWorld/EmberWarTests` (the regions; raiders holding the isles never own them; raiders coming over the sea take Vellhaven), and `web/src/map/mapData.test.ts`. `ArmyScenario.LoadWithEdge` makes Brookend an edge place.
- **Docs.** design.md §5 (Map) and §9 (captures), `web/README.md`, and the doc comments of `MapFile`, `Recipe`, `Captures` and `ScenarioFile.PlaceGoals`.
- **The Wheel of Time check.** It holds: an edge place is what a land across an ocean needs, one that sends armies and is never fought over as a whole. Regions are geography and not ownership, so a nation whose borders move in the war needs no change of region. A land that starts beyond the theatre and is later entered would need real places on the map instead.
- **Expected files changed:** none.
- **Merge.** `m5-one-world` hadn't moved from my base (89080f9), so there was nothing to merge. Edits to shared loader files are narrow: one line in `ScenarioFile.cs`, and one helper and a comment in `ScenarioFile.PlaceGoals.cs`.
- **Checks.** Release build without warnings. `dotnet test`: 1,899 passed, none skipped or failed (1,879 before), with the map layers present, so the committed maps were imported again and compared. In `web/`: `typecheck` clean, `test` 46 passed, `golden` 7 of 7, `smoke` "The page works". `compare-slices.sh` with 100 seeds and batches of 1,000: 900 runs and 9 batches, none differ.
- **For later tickets:**
  - 04: the location of a capture goal's error is the `where` that `ToGoal` is given, so it follows whatever you pass there. The map stays one file.
  - 20 and 24: give `regions` in the recipe and `region` on **every** place, edge places included, or the import fails. A region's name is free text, written into the map as place names are.
  - 26: an edge place may have an owner and fortifications in `places`, and no army may have a capture goal on it.
  - 28: region names are in `MapData.regions`, and each place's `region` is the id to group by.
