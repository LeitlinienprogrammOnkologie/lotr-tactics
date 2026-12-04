# 28: The whole world in the viewer

**Part:** 5C

**What to build:** The viewer leads with the War of the Ring and stays readable and smooth (spec, "The viewer").

**Blocked by:** 17, 27

**Status:** done

- [x] The War of the Ring leads the scenario list. The slices and the Ember War come after it.
- [x] An army can be followed as well as a company. Region names show when zoomed out.
- [x] The faction panel holds fifteen or so factions without crowding out the rest.
- [x] Every named character without a portrait shows initials, and the portrait prompts cover the new cast.
- [x] The smoke check plays the opening weeks within the same limits on long tasks and frame gaps.

**Done (agent), 4 December 2026:**

- **The War is served and listed first.**
  - `scripts/core.ts` copies the scenarios, maps, calendars and incidents of `data/` and of every fixture into `public/data/`, subfolders included, merged as `data/` lays them out. It fails if two sources serve one path with different contents (the Shire Reckoning is in both).
  - `core/protocol.ts` lists `war-of-the-ring` first, then the three slices and the Ember War. `scenarioPath` gives the War's `scenario.json` in its folder and a slice's file of its own, and the worker reads it.
  - `golden.ts` keeps ticket 29's way of reading the War from `data/`. I dropped my own change there at the merge.
- **Following an army.** Clicking any token follows it: a company as before, or an army.
  - `travel.ts` gives a `Focus` (kind and id) in place of a company's id. `followed` finds it in the snapshot, and `nearestFoe` works for either: the nearest company or army of a side hostile to its own, searched from where it stands once for all candidates.
  - The HUD (`data-kind`) shows an army's faction, strength and morale, with a morale bar, and its leader as its one member. The army's banner gets a frame, the camera keeps it in view, and the pursuit line and the arrival cards ("who") work for it too.
- **Region names when zoomed out** (`map/regions.ts`):
  - Each region with places is named at the middle of its places, larger regions first.
  - The names show below twice the zoom that fits the whole map. They are decluttered, and the places' names give way to them.
  - In the smoke's 1280×720 at Fit, 13 of the 32 regions are named on the real map and 16 on the schematic one. Up close, none are.
- **Routes as ways** (`map/terrain.ts`): `styles.css` drew every terrain but `road` as if it had no road.
  - Each terrain is now drawn as one of seven ways: highway (wider), road, lane (narrower), open (a dashed track), pass, underground (dotted) and water (blue).
  - A test reads every map the page serves and fails on a terrain the page doesn't know. That covers the War's 16 terrains and the Ember War's three.
- **The faction panel** (`watch/factions.ts`, `FactionPanel.tsx`):
  - A run of more than eight factions (`SHOWN_WHOLE`) gets one line per faction: swatch, name, bar and disposition.
  - The lines are grouped under their side, in the order the sides are declared and the neutral last. Each group folds.
  - The list is 30% of the page high and scrolls. A leader is named under the line only when not active, such as "Led by Thranduil, gave up"; otherwise hovering shows who leads.
  - In the smoke it takes 216 px of 720. At 1600×1000 Fate's panel starts on the first screen.
  - The slices and the Ember War (two to four factions) look as before, which the smoke's readings of their panels check.
  - The map's legend folds away under "21 factions" for such a run.
- **The end summary.** Its anchors scroll in a list 32% of the page high. The War played to its ending at 8× (day 477, 13 January 3020, in 118 s) shows all 43 anchors with all four buttons in sight at 1600×1000.
- **Initials and prompts.**
  - Every named character of every scenario offered shows one to three characters when it has no portrait. That's 50 in the War, and a test reads every cast.
  - A king numbered in roman numerals shows the number: "Bard II" gives "B2" where it gave "BI".
  - `docs/portrait-prompts.md` has 50 new prompts, one for each of the War's characters who has no portrait from a slice. They're by faction in the cast's order, written as the slices' are. Khamûl gets an alternative prompt for `black-rider-1`, since a portrait belongs to an id. "How to use them" has notes for the new kinds: Sauron, the beasts, the orcs, the Dead and the Ents.
  - A test checks that every character id of the War and the slices has a prompt heading.
- **Smoothness.**
  - The worker puts the map together, and lays it out where there are no positions. On the page, the layout of 142 places was a long task of about 105 ms at the start.
  - Rivers and routes (nearly two thousand paths on the War's map) are drawn once in map coordinates under one transform, with strokes that keep their width. Moving the camera no longer re-renders them.
- **The lookahead on the War: it needs neither of ticket 17's ideas.**
  - In the page, seed 1 played to day 150 at 8× in 40 s, 0.27 s a day, where ticket 17 measured 1.2 s.
  - Four placements on a hinge on day 150 showed in the panel in **342, 284, 263 and 244 ms** from the click, with no long task and no frame gap over 17 ms.
  - Under Node through `core.ts`, the replay from day 0 takes 125 ms to day 30, 171 ms to day 90 and **207 ms to day 150**. A day takes 1 to 2 ms to step and 3 to 4 ms for its snapshot (54 KB). Loading and starting take 410 ms.
  - These were measured before the merge of ticket 29, whose change of three chances doesn't change what a day costs.
- **The smoke check.**
  - It checks the scenario list's order and that the War is picked first, and picks the Road for its first run itself.
  - Last, it starts the War (seed 1). On day 0 it checks:
    - 142 places and 48 armies;
    - region names at Fit and none up close;
    - the Galadhrim followed, with "Lórien · strength 3,000 · morale 95" in the HUD and the frame on their banner;
    - the 21 factions' height and the folded legend.
  - Then it follows the hobbits again and plays at 4× to a day from 28 to 34. The status is only read every so often, so waiting for exactly day 28 could miss it, as my first probe of day 150 at 8× did.
  - The limits are unchanged. **The War's opening weeks: no long task, and a longest frame gap of 17 ms.** It's the same with the positions file taken away, on the schematic map. The longest gap in the whole check is still Rohan and the Ents' 50 ms, as ticket 12 found.
- **Without the positions file** the War works on the schematic map, laid out from the travel days. The whole smoke check passes that way too.
- **Not done: no card for a verdict on the last day.** The spec records it ("The ending rule's verdict has no card … Nor does a verdict condition met on the day the run ends"), and decisions.md says ticket 12's four findings aren't settled. Nothing in this ticket changes how a run ends on the page.
- **Tests (TDD, each red first):**
  - `core/protocol.test.ts`: the order, where each scenario is served, and that each exists.
  - `map/regions.test.ts`.
  - `map/terrain.test.ts`.
  - `map/travel.test.ts`: an army followed as a company is, and what the viewer follows found by its kind.
  - `watch/factions.test.ts`: crowded, the groups, and the leader's note.
  - `map/initials.test.ts`: roman numerals.
  - `map/cast.test.ts`: initials for every cast, and a prompt for every character of the War and the slices.
  - `npm test`: 90.
- **Docs.** `web/README.md`: the War first, following an army, ways, region names, the faction panel for many, the legend, the summary, the checks and the files. Design §11: ways, region names, and the faction panel's lines.
- **Wheel of Time check:** it survives.
  - The ways are keyed by terrain name, with "open" for a name the page doesn't know, and the test names any map's new terrain.
  - Regions come from the map file, and the eight-faction threshold counts any scenario's factions.
  - Only the smoke check and the scenario list name the War.
- **Expected files changed:** none. No golden run or data file changed.
- **Merge.** `m5-one-world` at c5c2156 (ticket 29) merged without conflict. I took its `golden.ts` (above).
- **Checks**, after the merge:
  - Release build with 0 warnings.
  - `dotnet test`: 2,434 passed, none skipped or failed.
  - `baseline/compare-slices.sh` with 100 seeds and batches of 1,000: 900 runs and 9 batches, none differ.
  - In `web/`: typecheck clean, `npm test` 90 passed, `npm run golden` 11 of 11 (the War's seed 1 among them), and `npm run smoke` with every check ok, with the War's positions file and without it.
- **For later tickets:**
  - 30 and later arcs: the smoke reads the War's seed 1 on day 0: 142 places, at least 20 armies, the Galadhrim at Caras Galadhon with 3,000, and 21 factions. A change to those needs the check changed too.
  - The Fit view of the whole map is the heaviest to draw. 14 days at 4× there had one frame gap of 83 ms, under the limit but near it. Following, the gaps stay at 17 to 33 ms.
  - A War run's start has one frame gap of about 230 ms while the first map is drawn. It isn't a long task, and it falls outside what the smoke times.
  - Many characters share a single initial (G for Grimbeorn, Gwaihir, Gollum, Galadriel and others). Colour and the hover tell them apart until they have portraits.
  - For the user to decide still: no card for a verdict on the last day (above).
