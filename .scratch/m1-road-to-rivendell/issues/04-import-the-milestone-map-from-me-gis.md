# 04: Import the milestone map from ME-GIS

**What to build:** A one-off import tool that turns the fetched ME-GIS layers (design §5) into the milestone's map, in the map format from ticket 03. That's about 15–20 places from Hobbiton to Rivendell, with routes following the road network. Scenarios switch from the hand-written map to the imported one.

**Blocked by:** 03

**Status:** done

- [x] The tool reads the place, road and river layers that the map-data fetch script downloads. If they're missing, it fails with a message saying how to fetch them.
- [x] Places are snapped to the road network, and routes follow the roads between them. Route lengths come from the road geometry.
- [x] Places the GIS layer lacks are added by hand at road and river crossings: Crickhollow, the Brandywine Bridge, Bucklebury Ferry, the Last Bridge and the Ford of Bruinen.
- [x] Routes the books need off the main road are included, such as the short cut to Bucklebury Ferry, the way through the Old Forest and over the Barrow-downs, and the way from Bree past the Midgewater Marshes towards Weathertop.
- [x] **No ME-GIS coordinates are committed**, because the repo is public and ME-GIS has no licence. The committed map holds only places, routes, terrain and travel days. Positions go to a local, git-ignored file that a later viewer can use. Design §13's open question is updated to record this.
- [x] Running the import twice gives identical output.

## Comments

**Done (agent):**

- Tool: `tools/LotrTactics.MapImport` (executable `map-import`, in the solution under `/tools/`). Run `dotnet run --project tools/LotrTactics.MapImport -- data/maps/road-to-rivendell.import.json`. It needs the layers from `tools/fetch-map-data.ps1` and fails with that hint if a `.shp` or `.dbf` is missing. It reads shapefiles itself (no package) and references the core only to validate the map it writes.
- Recipe: `data/maps/road-to-rivendell.import.json` holds names and choices, no coordinates. Places come from the place layer (`"gis"`, snapped to the nearest road within `maxSnapMetres`, or `"offRoad": true`), or are added by hand: `"crossing"` (where the road between two places crosses a named river) or `"along"` (a fraction of the way along the road between two places). Routes have `"way": "road"` (shortest path on the road network) or `"crossCountry"` (straight line). Road lines that end within `joinMetres` of another road, or cross it, are joined. Travel days are length / `kmPerDay[terrain]`, to 0.1 day.
- Output: `data/maps/road-to-rivendell.json` (17 places, 23 routes, ticket-03 format) and the positions file `data/gis/positions/road-to-rivendell.json`, which the existing `data/gis/*/` rule keeps out of git. It holds each place's position, its layer point and snap distance, and each route's length and line. Design §5 and §13 now say so.
- Map: Hobbiton, Frogmorton, Woodhall, Stock, Bucklebury Ferry, Bucklebury, Crickhollow, Brandywine Bridge, Old Forest, Barrow-downs, Bree, Midgewater Marshes, Weathertop, Last Bridge, Trollshaws, Ford of Bruinen, Rivendell. Woodhall and Crickhollow are `along` places; the bridge, ferry, Last Bridge and Ford are crossings. Old Forest, Barrow-downs, Midgewater Marshes and Trollshaws are off-road. Terrains: road, lane, fields, forest, downs, marsh, hills; the paces are starting values for ticket 05 to calibrate.
- The scenario now uses the imported map; the golden run still ends at Bree on 27 September, leaving the bridge a day earlier. The hand-drawn `data/maps/hobbiton-to-bree.json` is deleted (in the merge with tickets 06 and 09, once nothing referenced it).
- Seams under test: the tool's `Program.Run` on synthetic shapefile fixtures written by `tests/.../MapImport/ShapefileWriter.cs` (no ME-GIS content), the committed map, recipe and scenario (`MilestoneMapTests`), and the golden run. `TheCommittedMapIsWhatTheRecipeImportsFromTheLayers` re-imports and compares when the layers are present and is skipped otherwise. Determinism is checked by running the import in-process and again in a separate `dotnet` process.
