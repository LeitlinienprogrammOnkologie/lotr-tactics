# 09: Import the Fangorn and Westfold map

**What to build:** A new import recipe and map, **Fangorn and the Westfold** (`data/maps/fangorn-and-the-westfold.import.json` and `.json`), built by the existing map import tool from ME-GIS (spec, "Map and scenario data").

- It repeats the Westfold's nine places, routes and dated journeys with the same ids.
- It adds **Derndingle** (in the ME-GIS place layer) and **the western eaves of Fangorn**, added by hand on the way from Derndingle to Isengard.
- It adds forest routes joining the edge of Fangorn, Derndingle, the western eaves and Isengard.

`westfold.import.json` and `westfold.json` are untouched.

**Blocked by:** None (can start immediately)

**Status:** done

- [x] Every place has a description in our own words, copied into the map by the import.
- [x] **Calibration**, with each journey's source noted:
  - the Ents march from Derndingle on 2 March and reach Isengard that night (Appendix B, 2 March)
  - Éomer's ride from the edge of Fangorn on 30 February is checked to reach Edoras by 1 March
  - the Westfold's journeys are kept as they are
- [x] Gríma's flight to Isengard (2 to 5 March) is left uncalibrated, with the reason noted in the recipe.
- [x] The import writes the positions file under the git-ignored `data/gis/positions/`, and the committed map holds no coordinates (design §13).
- [x] Map import tests check the recipe against its calibration and the place list, skipping when the ME-GIS layers are absent, as `CalibrationTests` and `MilestoneMapTests` do.
- [x] The Westfold map and its tests are unchanged.

## Comments

**Done (agent):**

- **Map**: `data/maps/fangorn-and-the-westfold.json` ("Fangorn and the Westfold, imported from ME-GIS"), imported by `data/maps/fangorn-and-the-westfold.import.json` (`dotnet run --project tools/LotrTactics.MapImport -- data/maps/fangorn-and-the-westfold.import.json`). Positions go to the git-ignored `data/gis/positions/fangorn-and-the-westfold.json`, and a copy is in the main checkout's `data/gis/positions/` for the viewer. `westfold.import.json` and `westfold.json` are untouched, and so are their tests.
- **Places (11)**: the Westfold's nine, in the same order with the same ids and names (`edge-of-fangorn`, `edoras`, `westfold`, `helms-dike`, `hornburg`, `helms-deep`, `fords-of-isen`, `nan-curunir`, `isengard`), then:
  - `derndingle` ("Derndingle"), from the ME-GIS place layer, off the road
  - `western-eaves` ("Western Eaves of Fangorn"), added by hand three quarters of the way along the straight way from Derndingle to Isengard, about 10.6 km short of Isengard in the layers
  - Three descriptions differ from the Westfold's, because this slice starts on 30 February: the edge of Fangorn (no Ents roused yet), Edoras (the king under Gríma's counsel) and the Westfold (its people fleeing to Helm's Deep). The other six are the Westfold's own.
  - Wellinghall is in the place layer but not on the map. Merry and Pippin spent the night of 29 February there and went on to Derndingle on 30 February (Appendix B), so the scenario starts them at Derndingle and no journey needs it.
- **Routes (13)**: the Westfold's ten, each equal to the Westfold's (id, travel days, terrain, danger), then three forest routes, all cross-country:
  - `edge-of-fangorn-derndingle`: 1.0 days, danger 1, at the forest's pace
  - `derndingle-western-eaves`: 0.8 days, danger 2, set by the Ents' march
  - `western-eaves-isengard`: 0.2 days, danger 3, set by the Ents' march
  - So from the edge of Fangorn, Isengard is 1.5 days over the plains (the Westfold's route) or 2.0 days through the forest by Derndingle.
- **Calibration** (`calibration.journeys[]`, in order):
  - The Westfold's four journeys come first and are kept as they are: same stops, dates and events. Only one `travellers` note changed, since 2 March isn't this slice's first day.
  - (4) The Ents' march: Derndingle on 2 March, by the western eaves, to Isengard on 2 March. Appendix B, 2 March: the Entmoot ends that afternoon and the Ents reach Isengard that night. A journey dated the same day at both ends gets one day. It sets the forest's pace, 42.5 km a day.
  - (5) Éomer's ride: the edge of Fangorn on 30 February to Edoras on 1 March (Appendix B). It only checks: `edge-of-fangorn-edoras` is already 2.0 days from Gandalf's ride.
  - Paces: road 39.6 km a day, plains 58.9, forest 42.5. Road and plains are the Westfold's, so none of its routes moved.
- **Gríma's flight** is in a new `calibration.uncalibrated[]` list: Edoras on 2 March to Isengard on 5 March, with a `reason`. The books give no reason he took three days, or say which way he rode, so as a journey it would set or check routes he may never have taken.
- **Import tool changes** (`tools/LotrTactics.MapImport/`):
  - `Recipe.cs`: `along` takes either `"road": [a, b]` (as before) or `"crossCountry": [a, b]` with its `fraction`. `RecipeAlong(Fraction, Road?, CrossCountry?)`: exactly one of `road` and `crossCountry`, or the import fails naming the place. A place along a cross-country way is off the road, so only cross-country routes can lead to it, and its ends may be off the road too.
  - `calibration.uncalibrated[]` holds `RecipeUncalibratedJourney(Stops, Reason, Travellers?)`. `reason` is required, and the tool reads nothing else from it: it neither sets nor checks any route.
  - `MapImporter.cs`: `LocateByHand` places a cross-country place at `from.At.Towards(to.At, fraction)`. The fraction check is shared with roads, and the messages say "way" rather than "road" where either applies.
- **Seams under test**: the import tool on the invented world of `ImportFixture`, and the committed recipe and map.
  - `MapImportTests`: a place along a straight way, and `along` needing exactly one of `road` and `crossCountry`.
  - `CalibrationTests`: an uncalibrated journey sets and checks nothing, and must give its reason.
  - `FangornAndTheWestfoldMapTests`: places and names; every Westfold route repeated unchanged; Derndingle from the layer and the eaves by hand; the forest routes; positions git-ignored; no coordinates; and, with the layers, the committed map is what the recipe imports.
  - `FangornAndTheWestfoldJourneyTests`: the Westfold's journeys kept; Appendix B's dates and sources; the Ents' march by the eaves; Éomer's route the Westfold's; a lone traveller arriving on every dated stop of all six journeys; Gríma's flight uncalibrated with its reason; and, with the layers, every other route at its terrain's pace.
  - Suite: 1262 tests, all passing.
- **For tickets 10 and 11**:
  - The scenario starts on 30 February, so 30 February is tick 0, 1 March tick 1 and 2 March tick 2.
  - The Ents' army at march pace 1 leaving Derndingle on 2 March reaches Isengard the same day, through the western eaves. The tree-fellers at the eaves are 0.2 days from Isengard and 0.8 from Derndingle.
  - Éomer leaving the edge of Fangorn on 30 February reaches Edoras on 1 March.
  - Fangorn's cared-about places are `edge-of-fangorn`, `derndingle` and `western-eaves`.
  - Helm's Deep's anchors can use the same place ids.
- **Open**: the main checkout's `data/gis/positions/` holds no `westfold.json`, only `road-to-rivendell.json` and now `fangorn-and-the-westfold.json`. The viewer needs the Westfold's positions for Helm's Deep, so rerun that import there if it should show them.
