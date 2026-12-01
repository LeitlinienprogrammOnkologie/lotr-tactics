# 03: Place descriptions and the characters' portraits

**What to build:** Every place gets a description, in our own words from the books, which the viewer shows. The generated character portraits (docs/portrait-prompts.md) go on the map in place of the placeholders, and adding the next one takes no code.

**Blocked by:** 01, 02

**Status:** done

- [x] Every place in both maps has a description. It is written in the import recipe and copied into the map file by the map import, so re-importing keeps it. The core reads it as an optional part of a place and does nothing else with it (ADR-0005).
- [x] Hovering over a place shows its description. Clicking a place opens a card with its description, who holds it and how strongly it is fortified, who is there now, and the ways on with their travel days and terrain.
- [x] When the followed company comes to a place for the first time, including the place it starts at, a card says what the place is. A place it reaches and leaves on the same day counts. The day holds as long as a day worth noticing, and the clock does not stop for it.
- [x] Each character with a portrait shows it on the map, clipped to their circle, and beside their name in the status panel. The rest keep their initials.
- [x] Adding a portrait means saving the generated image as `web/portraits/<character id>.png` (git-ignored, any size) and running `npm run portraits`, which `npm run dev` and `npm run build` also run. The 512×512 JPEG it makes is committed, and the map finds it by itself.

## Comments

**Done (agent):**

- Core: `Place` gains an optional `Description`, which `MapFile` reads as an optional `"description"`. The importer copies it from the recipe's place (`RecipePlace.Description`) into the map file and leaves the key out for a place without one. Tests: `MapImportTests.APlacesDescriptionGoesFromTheRecipeToTheMapAndAPlaceWithoutOneHasNone`, `MapFileTests.APlaceMayHaveADescriptionForTheViewerToShow`, and `EveryPlaceHasADescriptionForTheViewer` for both maps. Both maps were re-imported. Only the place lines changed, and `TheCommittedMapIsWhatTheRecipeImportsFromTheLayers` passes for both. `dotnet test`: 1228 passed.
- Descriptions: 17 for the road to Rivendell, 9 for the Westfold, each one or two sentences on what the place is and what matters about it in the run, such as the ferry a rider can't cross or Rivendell where the Enemy's servants have no power. Design §13's own-words rule now names place descriptions too.
- Page: `travel.ts` `placesPassed` gives the places a company came to in a day from its positions before and after. It is what the trail is traced through, so a place reached and left on the same day, like Bree, counts. The page keeps the run's map from the worker's map message, laid out without positions, so the opening card at day 0 doesn't wait for the positions. Cards the clock didn't stop for now stack, up to three, each dismissible, so an arrival card doesn't hide that day's roll.
- Portraits: `scripts/portraits.ts` crops each original about its centre and scales it to 512×512 JPEG at quality 85 (50–70 KB), only when the original is newer. Without ImageMagick it says so and leaves the portraits as they are. `portraits.ts` lists `src/map/portraits/*.jpg` through Vite's `import.meta.glob`. `initials` moved to `initials.ts` so the Node tests don't load the glob. Character circles grew from radius 11 to 13 so faces read at the whole-map zoom. The 11 originals there are now (the hobbits, Strider, Glorfindel, the Witch-king, Aragorn, Erkenbrand, Gandalf and Saruman) were moved from `web/public/portraits/` to `web/portraits/`.
- Checks: `npm test` 21 passing. `npm run smoke` also checks that the run opens with a card describing Hobbiton, that picking Weathertop describes it, and that portraits are drawn. The turning-point check now looks only for day cards. The longest frame gap is 66–67 ms in repeated runs (50 ms with the portraits taken out; 160 px portraits made no difference), under the 100 ms limit. One run right after a full build saw 329 ms with no long task on the page; three reruns didn't repeat it. Seen in headless Edge screenshots, not by a person in a visible browser.
