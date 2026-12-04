# 24: Import the map

**Part:** 5C

**What to build:** `data/maps/war-of-the-ring.json` is imported from ME-GIS by a committed recipe and calibrated to Appendix B (spec, "The map"; design §5).

**Blocked by:** 12, 20

**Status:** done

- [x] The map has the reviewed places, regions and edge places. Its test imports it again from the layers and compares, and skips without them.
- [x] The dated journeys arrive on their dates: the slices' journeys, the Fellowship's to Amon Hen, Frodo and Sam's to Mount Doom, the Grey Company's, and the ride to Minas Tirith. Any that mislead the calibration are recorded as uncalibrated, with the reason.
- [x] Every place can be reached from every other, edge places included.
- [x] Every place has a description, in our own words.
- [x] No committed file holds a coordinate.

**Done (agent), 4 December 2026:**

- **The files.** `data/maps/war-of-the-ring.import.json`, the recipe, and `data/maps/war-of-the-ring.json`, the map it imports (`dotnet run --project tools/LotrTactics.MapImport -- data/maps/war-of-the-ring.import.json`). The import also writes `data/gis/positions/war-of-the-ring.json`, which git ignores. Paths in the recipe are relative to it: `../gis/me-gis/...`, `../calendars/shire-reckoning.json`. No change to the import tool was needed.
- **What's in it is the accepted place list** (`docs/war-of-the-ring/places.md`, as the user accepted it on 4 December), read from its tables: 142 places in 32 regions, in the list's order, with `harad`, `umbar` and `rhun` as edge places; each place taken from the layer or added by hand as its "Placed" column says; 218 routes with the list's ends, way, terrain and danger, so each id is `<from>-<to>` in the list's order; and the 19 dated journeys in its order. `kmPerDay` is `{ "sea": 60 }` only, `maxSnapMetres` 6000, `joinMetres` 500. **Every route's days come out as the list's trial days, all 218**, and every slice route keeps its days, danger and id. The later slices' `road` is `highway` here and Fangorn's `forest` is `entwood` (question 1), so 11 of their 13 routes differ from their maps in terrain only. I checked again that no way on this map is quicker than a slice's own between two of its places (454 ordered pairs).
- **Paces** the journeys set, in km a day: road 14.5, lane 15.5, fields 22.9, forest 15.3, downs 24.7, marsh 13.5, hills 14.4, plains 58.8, highway 47.7, entwood 42.5, moor 6.4, mountain 13.1, underground 27.2, river 23.6, waste 9.3, and the sea 60 from `kmPerDay`. The farthest any place is from another is 74 days, from the Grey Havens.
- **Descriptions**, in our own words, of one or two sentences, as the slices' are. The slices' 28 places keep their recipes' descriptions, but for three that told of what hasn't happened on 23 September 3018: the edge of Fangorn (Éomer's slaughter of the Orcs), the Fords of Isen (Théodred's death) and the Westfold (its people fleeing to Helm's Deep). Those now say what the place is.
- **Journeys.** The slices' seven come first exactly as their recipes have them, events and all. The twelve new ones have an event at every dated stop, saying what happened and its source. I checked the dates against the Valarguild's copy of Appendix B's Great Years, as ticket 20 did, and they agree.
- **Where the map departs from places.md** (I didn't edit it):
  - Its last uncalibrated row, "the journeys after the war", is three journeys here, each with stops and dates from Appendix B: Arwen's from Rivendell by Lórien and Edoras to the city (1 May to 1 Lithe 3019), Théoden's funeral escort from Minas Tirith to Edoras (19 July to 7 August), and Gandalf and the hobbits from Rivendell to Bywater (5 October to 2 November). Each has a reason of its own, as "slow on purpose" fits only the funeral: Arwen's company halted a week in Lórien and took fifteen days from Edoras to the city, which the Rohirrim ride in six, and the hobbits, on ponies, were slower than walkers from the Ford to Bree, with a halt there, and quicker from Bree to the Bridge.
  - Gríma's uncalibrated journey is the Fangorn slice's, as it is, travellers, events and reason, rather than the list's shorter words.
  - The other reasons are the list's, a little longer in two: the Black Riders' names "places.md, question 2" rather than "question 2", and Glorfindel's adds that Asfaloth outpaces any walker.
  - The list couldn't find Linhir on 11 March in Appendix B. It is there, and the event says so. And Appendix B dates only the attack on Weathertop on 3 October, not Gandalf leaving it on the 4th, which the event says too.
- **Tests** (`T/MapImport/`):
  - `PlaceList` reads the reviewed document's tables (regions, places, routes, journeys, uncalibrated journeys), so the map is checked against what the user accepted, not against itself.
  - `WarOfTheRingMapTests` (12): the places, regions and edge places are the list's; so are the routes, their ids and the recipe's ways; the recipe places each place as the list says; every place reaches every other; every place has a description of its own; the Road slice's places and routes are all here unchanged, and the later slices' with only the two terrains renamed; positions go only to the git-ignored folder; no `at`, `line` or metres in the map or the recipe, and, with the layers, none of the positions file's numbers of a thousand or more (its coordinates and lengths) in either; and, with the layers, the committed map is what the recipe imports.
  - `WarOfTheRingJourneyTests` (26): the journeys are the list's, in order; the slices' come first as they are; every dated stop has an event; **a lone traveller on the map cut down to each journey arrives on every date, for each of the 19**, as the Fangorn slice's test does it; the uncalibrated ones are the list's, with the last row as three journeys after 25 March 3019, each with a reason and only the map's places and dates the calendar reads; Gríma's is the Fangorn slice's; and, with the layers, every other route goes at its terrain's pace, the sea at 60 km a day.
  - The three that need the layers skip without them, as the slices' do.
- **Docs.** Design §5: the map's theatre now reaches the Grey Havens and the North Kingdom (question 4), it has 142 places in 32 regions from the reviewed list, and a terrain's name is also a pace, so riders and walkers need two names, and a terrain no journey crosses takes `kmPerDay`.
- **Wheel of Time check:** nothing generic was built, only content. The import already took everything this map needed.
- **Expected files changed:** none. No scenario loads the map yet (25 to 27 do), and no slice file changed.
- **Merge.** `m5-one-world` hadn't moved from my base (81fcd1e), so there was nothing to merge.
- **Checks.** Release build with 0 warnings. `dotnet test`: 2,341 passed, none skipped or failed (2,303 before), with the layers present. `compare-slices.sh` with 100 seeds and batches of 1,000: 900 runs and 9 batches, none differ. The web checks weren't run, since nothing they read changed: `core.ts` copies only the fixtures, though it will now also copy the new positions file where the layers are.
- **For later tickets:**
  - 25 to 27: from `data/scenarios/war-of-the-ring/scenario.json` the map is `../../maps/war-of-the-ring.json` and the calendar `../../calendars/shire-reckoning.json`. Route ids are `<from>-<to>` in the list's order, so check one in the map before naming it in a route preference.
  - 25: incidents that name `road` or `forest` reach Rohan's and Fangorn's routes only if they also name `highway` or `entwood` (ticket 20's note).
  - 28: the map has 16 terrains: road, lane, fields, forest, downs, marsh, hills, plains, highway, entwood, moor, mountain, underground, river, sea and waste. `data/maps/` isn't served yet, and the positions file is there wherever the import has been run.
  - The tests read `places.md`'s headings and tables (`## The places`, `## The routes`, `## The dated journeys` and their rows), so a change to the list there goes with the same change to the recipe, and a rewrite of the questions above them touches nothing.
  - Anyone changing the recipe: run the import, then `WarOfTheRingMapTests` and `WarOfTheRingJourneyTests`. A changed place or pace can round a short route to 0.0 days, which the import refuses, and moves the days of every route after the journeys that set its terrain.
