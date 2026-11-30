# 04: Import the milestone map from ME-GIS

**What to build:** A one-off import tool that turns the fetched ME-GIS layers (design §5) into the milestone's map, in the map format from ticket 03. That's about 15–20 places from Hobbiton to Rivendell, with routes following the road network. Scenarios switch from the hand-written map to the imported one.

**Blocked by:** 03

**Status:** ready-for-agent

- [ ] The tool reads the place, road and river layers that the map-data fetch script downloads. If they're missing, it fails with a message saying how to fetch them.
- [ ] Places are snapped to the road network, and routes follow the roads between them. Route lengths come from the road geometry.
- [ ] Places the GIS layer lacks are added by hand at road and river crossings: Crickhollow, the Brandywine Bridge, Bucklebury Ferry, the Last Bridge and the Ford of Bruinen.
- [ ] Routes the books need off the main road are included, such as the short cut to Bucklebury Ferry, the way through the Old Forest and over the Barrow-downs, and the way from Bree past the Midgewater Marshes towards Weathertop.
- [ ] **No ME-GIS coordinates are committed**, because the repo is public and ME-GIS has no licence. The committed map holds only places, routes, terrain and travel days. Positions go to a local, git-ignored file that a later viewer can use. Design §13's open question is updated to record this.
- [ ] Running the import twice gives identical output.
