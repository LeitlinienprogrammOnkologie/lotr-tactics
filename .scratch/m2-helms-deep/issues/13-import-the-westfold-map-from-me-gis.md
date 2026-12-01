# 13: Import the Westfold map from ME-GIS

**What to build:** The second milestone's map, built the same way as the first (spec, "Map and scenario data"; design §5 and §13). An import recipe for the Westfold makes a map of roughly 10–15 places: Edoras, the Fords of Isen, Isengard, the edge of Fangorn, Helm's Dike, Helm's Deep (the Deeping Wall), the Hornburg and the places between. Places ME-GIS lacks are added by hand. Travel days are calibrated to dated journeys from Appendix B and the story, such as Théoden's ride from Edoras to Helm's Deep and Isengard's march by the Fords of Isen. The committed map holds no coordinates, and positions go to the git-ignored positions folder.

**Blocked by:** None (can start immediately)

**Status:** ready-for-agent

- [ ] An import recipe names the places and routes, with each dated stop in its calibration verified against Appendix B or the story and its source noted.
- [ ] Running the import tool on the pinned ME-GIS layers writes the committed map and the local positions file. A test, which skips without the layers, shows the committed map is what the recipe imports.
- [ ] The calibration tests show the dated journeys arrive by their dates, and routes off them go at the pace their terrain sets.
- [ ] No coordinates or geometry derived from ME-GIS are committed.
