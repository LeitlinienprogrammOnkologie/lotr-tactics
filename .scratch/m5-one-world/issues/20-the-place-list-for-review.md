# 20: The place list, for review

**Part:** 5C

**What to build:** `docs/war-of-the-ring/places.md` lists the War of the Ring's places for the user's review, before the map is imported (P11; spec, "The map").

**Blocked by:** None, can start immediately

**Status:** done

- [x] About 150 places in named regions, with Harad, Rhûn and Umbar as edge places. Each has an id, its name in the ME-GIS layer or how it's added by hand, and a line on why it's there.
- [x] The slices' places keep their ids, and one place has one id.
- [x] The routes between them, with terrain and danger, and the dated journeys that calibrate them, each with its source in Appendix B.
- [x] Names and facts only, in our own words. No coordinates (design §13).
- [x] The user has reviewed it.

**Done (agent), 3 December 2026:** the document is written and checked, and waits for the user's review. The last box is theirs.

- **The document.** `docs/war-of-the-ring/places.md`: eight questions with a proposal each, then 142 places in 32 regions (3 edge places, the slices' 28 among them, 96 placed by an ME-GIS name and 46 by hand), every faction's seat, 218 routes with terrain, danger and trial days, 19 dated journeys, 13 left uncalibrated with the reason, Appendix B's names that go by another name, and what was left out on purpose.
- **Spots.** Tolkien's own names among the layer's points come first. The one name the layer marks as MERP's is `Carach Angren`, and it's Tolkien's own too. Where the layer has no road, or one that goes far round, the route is straight.
- **Paces.** A route takes everyone the same days and the import pools a pace by the terrain's name, so riders' and walkers' roads need two names: `highway` beside `road`, and `entwood` beside `forest`. With one of each, seven slice routes change (question 1). `moor` is the Company's slow way to Hollin.
- **Sources.** The repo has no copy of the books. The dates are from memory, checked against the Valarguild's copy of Appendix B's Great Years (linked in the document). Linhir on 11 March is the one I couldn't find there by name.
- **Checks**, with throwaway scripts that read the document itself:
  - Each ME-GIS name is in the layer exactly once. Place ids and names, and region ids and names, are unique, and none is both a region's and a place's.
  - The slices' places keep their id, name and spot, and their routes their id, danger and days. Two terrains were renamed as above.
  - Every place can be reached by the routes, each journey's stops are joined by routes, and every id named anywhere in the document is in the list.
  - No coordinate or length appears, and none of the trial's positions does.
  - The real importer takes a recipe built from the document, all 19 journeys arrive on their dates, and the days are the document's. No new way is quicker than a slice's own between any two of its places (191 pairs).
- The suite wasn't run, since nothing but this document and this file changed.
- **For later tickets:**
  - 21: on 23 September 3018 Gandalf is in Rohan, riding for the Isen (`westfold` is nearest), Gollum is in `moria`, and Boromir is past Tharbad (`the-angle` is a guess). *Unfinished Tales* has the Witch-king's camp at `andrath`, while the Road slice starts him at Weathertop.
  - 22, 26, 27: armies choose their way by days alone and don't weigh a route's danger. So Rohan's quickest way to Pelargir is the Paths of the Dead, in 6.2 days, and any army can take Moria, the boats and the Morgul pass.
  - 23: Gandalf's rides and Glorfindel's can't keep the books' dates at these paces (question 2). Anchors must bring them, or the dates slip. A pace for companies would be an engine change, and isn't in the spec.
  - 24: keep the journeys in the document's order, because an earlier one's routes keep their days. `sea` at 60 km a day is the only `kmPerDay`, and `maxSnapMetres` 6000 is enough. The importer refuses a route that rounds to 0.0 days, so moving a place or a pace can break a short one. The new places still need descriptions, and the slices' are in their recipes.
  - 25: the slices' incidents that name the terrain `road` must also name `highway`, or they'll stop happening in Rohan. The one that names `forest` likewise needs `entwood` if it should reach Fangorn.
  - 28: `web/src/styles.css` draws every route that isn't `.terrain-road` as no road, so `highway` and `lane` need a look. A terrain's name must stay one word, since it becomes a CSS class. Harad, Umbar and Rhûn stretch the drawn map.
  - 29: every slice route keeps its days, and no new way undercuts them in days. What the new ways do to the Road's shares is still for that ticket to measure.
  - The Moria arc and after: the Company's way by Moria takes 25 days against 19.6 by the High Pass, the Morgul pass is quicker than Shelob's Lair, and nothing stops a company at the Black Gate. Route preferences are needed, as Frodo has on the Road.

**Done (agent), 4 December 2026:** the user accepted every proposal in the document as written, so the last box is ticked and the ticket is done.

- **The document** now reads as the decided plan that ticket 24 builds from. "Questions for you" became "What the review decided": each of the eight questions with the answer it now has, in a sentence or two, dated 4 December 2026. The status line and the line on how to review it say so instead. Nothing else in it changed, since ticket 24 was being built from it at the same time.
- **Two answers point to the later lists**, where those settled what this one left open: question 2's Gandalf goes straight to Rivendell (the cast's question 6), so no anchor brings him to Bree, and question 5's men of Khand count with the Easterlings, mustered at `rhun` in `easterling-axemen` (the armies), not at Harad as first proposed here. Neither changes a place or a route.
- The suite wasn't run, since nothing but documents changed.
