# 09: Import the Fangorn and Westfold map

**What to build:** A new import recipe and map, **Fangorn and the Westfold** (`data/maps/fangorn-and-the-westfold.import.json` and `.json`), built by the existing map import tool from ME-GIS (spec, "Map and scenario data").

- It repeats the Westfold's nine places, routes and dated journeys with the same ids.
- It adds **Derndingle** (in the ME-GIS place layer) and **the western eaves of Fangorn**, added by hand on the way from Derndingle to Isengard.
- It adds forest routes joining the edge of Fangorn, Derndingle, the western eaves and Isengard.

`westfold.import.json` and `westfold.json` are untouched.

**Blocked by:** None (can start immediately)

**Status:** ready-for-agent

- [ ] Every place has a description in our own words, copied into the map by the import.
- [ ] **Calibration**, with each journey's source noted:
  - the Ents march from Derndingle on 2 March and reach Isengard that night (Appendix B, 2 March)
  - Éomer's ride from the edge of Fangorn on 30 February is checked to reach Edoras by 1 March
  - the Westfold's journeys are kept as they are
- [ ] Gríma's flight to Isengard (2 to 5 March) is left uncalibrated, with the reason noted in the recipe.
- [ ] The import writes the positions file under the git-ignored `data/gis/positions/`, and the committed map holds no coordinates (design §13).
- [ ] Map import tests check the recipe against its calibration and the place list, skipping when the ME-GIS layers are absent, as `CalibrationTests` and `MilestoneMapTests` do.
- [ ] The Westfold map and its tests are unchanged.

## Comments
