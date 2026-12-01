# 01: The map, with placeholders for the characters

**What to build:** Runs are hard to follow from the chronicle alone. The viewer gets the map design §11 describes: the place graph drawn over the rivers from the map layers, with the run's companies and armies as tokens that move along the routes. Each main character is a circle that will hold an icon depicting them; until then it is a placeholder.

**Blocked by:** none (builds on `.scratch/browser-engine/`)

**Status:** done

- [x] The map shows the scenario's places, named, and its routes, where the map import puts them, over the rivers around them. Without the map layers on the machine, it shows a schematic map laid out from travel days instead, and says so.
- [x] Each place shows its owner, its fortifications and any battle being fought there.
- [x] Companies are clusters of their characters, each a circle in their faction's colour with a placeholder (their initials) where their icon will go, and their state (subdued, corrupted, gave up, killed) shown on it. Giving a character an icon is one image and one line.
- [x] Armies show their faction, strength and morale. Tokens at one place spread around it; tokens on a route stand as far along it as they have travelled, and glide there from tick to tick.
- [x] The map pans and zooms, and fits the whole map on demand. Hovering says what anything is.
- [x] Coordinates derived from ME-GIS stay off git and are never published (design §13).

## Comments

**Done (agent):**

- Core: the snapshot gains what the map colours by. `CharacterSnapshot.Faction` is the faction a character is in now (`CharacterStates.FactionOf`, so one who switched side shows in their new faction), `RunSnapshot.Factions` lists `FactionSnapshot(Id, Name, Side)` in the scenario's order, and `PlaceSnapshot.Fortifications` comes from `Scenario.FortificationsOf`. `Side` is written as `"good"`, `"evil"` or `"neutral"`. The golden snapshot gained these fields and nothing else changed in it; it was re-pinned on purpose (`RunSnapshotTests`: fortifications, factions with sides, characters' factions).
- Map import: the positions file gains `"rivers"`: every river within the area the places and route lines span, widened on every side by a quarter of its longer side, cut at its edges (Liang and Barsky) and simplified to a thousandth of that side (Douglas and Peucker), with its name when the layer has one. About 1,500 points for the road to Rivendell and 1,100 for the Westfold. `MapImportTests.ThePositionsFileHoldsTheRiversAroundTheMapClippedToItsEdgesForTheViewerToDraw`. No coastline: neither slice's area reaches the sea, and the recipes have no coastline layer.
- Page: `npm run core` also copies `data/gis/positions/*.json` into `public/gis/positions/` (gitignored) when they exist. The worker sends the run's map file to the page when a run starts (`{ kind: 'map' }`); the page reads the positions with it, or lays the places out schematically (stress majorization on shortest travel days, the same every time) and says so.
- `web/src/map/`: `MapView.tsx` draws in screen pixels, so markers and names keep their size at any zoom: rivers, routes (roads solid, other terrain dashed), places (a circle, or a square growing with fortifications, outlined in the owner's colour), a pulsing red ring where armies of opposite sides stand, names that crowd out the less important ones (battles, then places with tokens, then fortified ones), and tokens. A company is a framed cluster of its characters, up to four a row; an army a banner in its faction's colour with its strength and a morale bar. Tokens at one place stand on a ring around it, tethered to it; on a route, at their fraction of its line by length, turned round when they travel from its second place. Tokens glide over 280 ms between ticks, except while the map is dragged or zoomed. A legend lists the factions and their sides.
- Placeholders: `portraits.ts` maps a character's id to an image; until it has one, the circle shows their initials on their faction's colour (`initials`: "The Witch-king" WK, "The first Black Rider" R1, so the eight riders are told apart). An image is clipped to the same circle.
- Colours: `theme.ts` gives the slice factions their own colours (the Free Peoples blue, Rohan green, Mordor red, Isengard grey, Fangorn brown) and any other faction the next free colour for its side. The core still knows nothing of Middle-earth (ADR-0005); the look is the viewer's.
- Checks: `npm test` (new: Node's test runner, no dependency) covers where tokens stand on routes, the fit and zoom, the schematic layout, rings, decluttering and initials. `npm run smoke` now also checks that the map drew the places and characters and that the hobbits' company moved on it. `npm run golden` matches all 4. `dotnet test`: 1222 passed, none skipped, because the map layers are now on this machine.
- Seen in headless Edge screenshots of both slices, unzoomed and zoomed. Not checked by a person in a visible browser. The Shire and the Deeping-coomb are crowded at the whole-map fit, so names there give way and tokens overlap places until you zoom in.
