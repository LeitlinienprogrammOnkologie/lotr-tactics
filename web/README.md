# web: the viewer

A Vite + React + TypeScript page that runs the core as WebAssembly in a Web Worker (ADR-0004, amendment of December
2026). It starts a run of a slice scenario, or of the Ember War, the invented test world with three sides, steps or plays
it, and shows it on a map beside its chronicle and its anchors, where Fate can place or withdraw while the run plays.

The viewer knows no side of its own. A run's sides, and which are hostile to each other now, come from the snapshot
(ADR-0009, `src/core/sides.ts`), and the sides take their colours from a palette in the order the scenario declares them
(`src/map/theme.ts`): the first blue, the second red, the third purple, the fourth orange.

## Watching a run

Quiet days pass at the chosen speed (1× is 1.5 s a day; ½× to 8×). A day with a sighting holds longer, and a turning
point (an anchor rolling, an encounter, a death, a battle, a faction changing side, two sides becoming hostile or making
peace, a dominated character going free, a faction's leader succeeded, the war's verdict) longer still. Days with a foe close by, or a
turning point coming, slow down too. Each day worth noticing is laid over the map as a card; an anchor's card shows its chance and
whether it came to pass. With **Stop at turning points** on, the clock stops the day before an anchor rolls, so Fate
can shift it from the card, and at turning points it gave no warning of. Where Fate can place only on hinges (below), the
card for her moment offers only those, and the clock stops for any other anchor once it has rolled. **Space** plays, pauses
or continues, **→** steps a day, and **1** to **5** pick the speed.

The chronicle shows each day once. **Key events** folds away departures; **Everything** shows them. The end of a run is
summed up, with the next seed a click away.

The war's **verdict** (design §10) has a card of its own, with the side it was decided for, and the run plays on past it.
The summary names it too. The summary and the transport offer to **Play on** after the ending. Then the days go by as
before, with the status line saying how the run ended and on which day. Nothing ends it again, and Fate is closed, so the
clock no longer stops to warn her of an anchor.

The **faction panel**, under the chronicle, shows each faction's leaning across the sides. With exactly two sides hostile
to each other, as in the slices, that is its disposition on one bar from −100 (the second side, evil, on the left) to +100
(the first, good, on the right), with the number beside it. The bar is marked where a faction joins a side, at ±60 (solid),
and where one on a side falls back to neutral, inside ±30 (dashed), so the gap between them shows (design §5). It is
filled from the middle in the colour of the side the faction is on now, so a neutral faction at +45 and a good one at
+45 look different. Under each bar is the faction's leader, with their state when they are not active ("Led by Théoden,
dominated by Gríma"), since that decides where they pull their faction, or "No leader". The needle glides as the
disposition moves from day to day. On Helm's Deep and the road to Rivendell nothing moves a disposition and no faction
has a leader, so the panel stands still. On Rohan and the Ents it doesn't: Fangorn starts neutral at +42 and moves as
the Entmoot argues and Saruman's tree-fellers cut at its eaves, until it joins the good side, and Rohan starts led by
Théoden, dominated by Gríma, until Gandalf heals him.

With more sides, or two at peace with each other, each faction has a small bar for each side instead, in the order they
are declared, from −100 to +100 toward that side, marked at +60 and +30. The side it is on is in bold, and only that bar
is filled in the side's colour. On the Ember War, Quillmere leans toward the Crown, the Marches and away from the horde
until it joins the Crown, and then away from the Marches too once the two have fallen out. Why it is paced this way, and what other games do:
[research](../.scratch/viewer-map/research-watching-a-run.md).

**Fate's panel** has her points, as pips, and the anchors. In the slices a point buys 10 percentage points on any anchor
(design §3), and the panel lists them all in the scenario's order, each with its chance, what came of it, and buttons to
shift it by 10 or 20 either way or withdraw.

Where the odds price her points, as on the Ember War, the panel is for a whole war's anchors (design §11):

- Every anchor is there from the first day, grouped by arc, each arc with how many of its anchors and hinges are still to
  come. An arc folds away with a click. Anchors without an arc are one group, with no heading when there's no other.
- **Near ones come first**: those about to roll (from the worker's lookahead), then those that could roll any day, then those
  whose dates, or the dates of the anchors they need, let them roll only later ("Not before day 148"), the nearest first. Those
  that rolled or can no longer come to pass are last. The arcs are in the order of their nearest anchors.
- An anchor that follows from another of its arc is folded under it, with no buttons, and the fold says when one in it is
  about to roll. A **hinge** never folds: one that follows from another anchor stands by itself and says which. So does an
  anchor that follows from one in another arc.
- A hinge has its source, its chance, and **−1 less likely** and **+1 more likely**. A button the core would refuse is off
  and says why when you hover over it. With points on it, the hinge also says its chance once the early bonus counts for all of
  them, and from which day, and the button to withdraw says how many points would come back and how many would be lost. Points
  lost have dashed pips.

It never says how much a hinge would move the war: that is Fate's to judge.

## The map

The map draws the scenario's places and routes, with each place's owner (its outline's colour), its fortifications (a
square, bigger the stronger) and any battle there (a red ring). Companies are clusters of circles, one for each
character, in their faction's colour; armies are banners with their strength and a morale bar. Tokens glide along the
routes through each day and leave a trail, with a dashed arrow to where they are making for.

The viewer follows one company, the biggest on the first side declared (good, in the slices) unless you
click another. A panel over the map shows
where it is making for, its nearest foe in travel days with a meter that fills as the foe closes, and its members' will
and hope; on the map a red line joins it to that foe while the foe is within four days. With **Follow** on, the camera
keeps it in view, with its foe when close. Drag to pan or scroll to zoom, which hands the camera back to you, and
**Fit** shows the whole map again. Hover over anything for what it is.

Every named character has a card: their portrait, faction and state, where they are and with whom, any army they lead
and items they hold, their will and hope, and their five ratings (prowess, stealth, perception, leadership and
persuasion, 1 to 10; hover over one for what it is used for). Open it from the **Cast** list under Fate's panel, which
lists everyone by faction, the fallen too, or by clicking a member of the followed company over the map, or a
character's circle on the map.

A **dominated** character, subdued and held where they are by a named character not of their own side, their dominator
(design §5), is said to be "dominated by" that character, by name: on their card, under their name in the cast, and
when you hover over them on the map or over the map's status panel. A captive is "held captive" instead. When the
dominator leaves them, or an anchor frees them, the chronicle says so and the words go.

The colours that follow side follow it as it changes during a run: a faction with no colour chosen for it takes its
side's (a neutral one is grey), the legend gives each faction's side now, trails are solid for the first side declared,
the red ring marks armies of hostile sides at one place, and the followed company's foe is the nearest of a side hostile
to its own now. Allies standing together are marked by no ring, and have one from the day they fall out. The slice
factions keep their own colours whatever side they are on.

Each character's circle holds their portrait, or until they have one, their initials on their faction's colour. To
give a character a portrait, save the generated image as `portraits/<character id>.png` (or .jpg or .webp, any size;
the prompts are in [docs/portrait-prompts.md](../docs/portrait-prompts.md)) and run `npm run portraits`, which
`npm run dev` and `npm run build` also run. It crops and scales it with ImageMagick 7 to a 512×512 JPEG in
`src/map/portraits/`, and the map picks that up by itself. The originals stay out of git; the small JPEGs are
committed.

Every place has a description, written in the map's import recipe (`maps/*.import.json` in each slice's fixture, `tests/LotrTactics.Tests/Fixtures/<slice>/`), which the map import
copies into the map file. Hover over a place for it, or click the place for a card with its description, who holds
it, who is there and the ways on. When the followed company comes to a place for the first time, including where it
starts, a card says what the place is. The map file's regions and edge places (design §5) reach the page the same way,
in `MapData`, though nothing draws them yet.

The committed maps hold no coordinates (design §13), so where places lie comes from the ME-GIS layers on this machine:

```sh
pwsh tools/fetch-map-data.ps1                    # or powershell -File, from the repo root
dotnet run --project tools/LotrTactics.MapImport -- tests/LotrTactics.Tests/Fixtures/road-to-rivendell/maps/road-to-rivendell.import.json
dotnet run --project tools/LotrTactics.MapImport -- tests/LotrTactics.Tests/Fixtures/helms-deep/maps/westfold.import.json
dotnet run --project tools/LotrTactics.MapImport -- tests/LotrTactics.Tests/Fixtures/rohan-and-the-ents/maps/fangorn-and-the-westfold.import.json
```

The import writes `data/gis/positions/`: places, route lines and the rivers around the map, all gitignored.
`npm run core` copies them into `public/gis/` (gitignored too) for the page. Without them the page still works, on a
schematic map laid out from the routes' travel days.

Needs the .NET SDK (no workloads) and Node 24 or later.

```sh
cd web
npm install
npm run dev        # publishes the core, copies it and the data into public/, and serves the page
```

`npm run build` makes the same page in `dist/`, and `npx vite preview` serves it. Nothing is deployed.

## Checks

- `npm run golden`: plays the golden runs that `tests/LotrTactics.Tests/GoldenRuns/golden-runs.json` defines, as the
  .NET golden-run tests do, through the core in WebAssembly under Node, with Fate's inputs made live on their ticks,
  and compares each chronicle with the golden file's, byte for byte. The CLI's army and Fate reports after the
  chronicle are not compared: they are the CLI's, not the core's. Where the file gives the probability a hinge rolled at
  with Fate's points on it, that is compared to the last bit, and where it gives part of a snapshot, so is what the exports
  say of those anchors and of Fate on that tick. Each of the Ember War's runs is played twice, the second time from a folder
  the check splits its scenario file into.
- `npm run smoke`: builds the page and drives it in headless Microsoft Edge or Chrome, whichever is installed
  (playwright-core, no browser download). It plays a run to its end at 4× without stopping, places while it plays,
  checks that the map drew the places and tokens, that the hobbits' company moved on it, that the faction panel shows
  the Free Peoples and Mordor at their fixed dispositions with no leader, that a turning point showed as a card and
  that the end was summed up, and fails on any long task on the page (50 ms or more) or a gap of 100 ms
  or more between animation frames. Then it plays Rohan and the Ents, seed 1, with Fate raising Théoden's healing to
  a certainty: it checks that the map drew Derndingle and the Western Eaves, that on day 0 the faction panel shows
  Fangorn neutral at +42 and Théoden dominated by Gríma, that Treebeard and Gríma show their initials, and, day by day
  as it plays, that Fangorn's disposition moves until it joins the good side and that Théoden reads as dominated until
  he's freed, with the same limits on long tasks and frame gaps. Then Helm's Deep, seed 14: one bar for each faction, and
  the battle marked at the Hornburg until it falls. Last the Ember War, seed 1: a bar for each side for each faction,
  Quillmere moving until it joins the Crown, the card for the allies falling out and the peace with the horde, and no
  battle marked where the allies stand together at Scorchgate until they have fallen out. It also checks the verdict's
  card some days before the ending, the summary naming the verdict, and, once it has taken the offer, that the days go on
  after the ending, which stands. All with the same limits. On the Ember War's day 0 it reads Fate's panel: every anchor, with
  those that follow folded under theirs without buttons, and buttons on its hinge alone. It places a point against the hinge,
  reads both its chances and what a withdrawal would return, takes the point back and places it again, and then checks that the
  card for Fate's moment offered nothing but the hinge while the run played.
- `npm test`: the map's geometry, its regions and edge places as read from the map file, travel along the routes
  (including the places passed in a day) and the hunt's travel days, sides and colours as they change, the sides'
  palette, the battle marker, the pacing (the politics' turning points too), the verdict's card, the offer to play on and what the page asks for then, the disposition bars (where a disposition sits on one, which threshold zone it's in, and when a faction has
  one bar or one for each side), the leader's and the dominated's words, the
  placeholders' initials, how Fate's panel groups, folds and orders a whole war's anchors, where she can place a point and why
  not, and the panel's words for a hinge, with Node's own test runner.
- `npm run typecheck`.

`dotnet test` doesn't run these, so the .NET suite needs no Node.

## How it fits together

- `src/LotrTactics.Browser` (in the solution) compiles the core to WebAssembly with the interpreter and exports
  `RunExports` to JavaScript: start, step, play on, place, withdraw, snapshot and chronicle pages, strings and JSON in and out.
  It also says which files a scenario file references, its listed files among them (design §2), so the page fetches a
  scenario in a folder without listing the folder.
- `npm run core` (`scripts/core.ts`) publishes it in Release and copies `_framework/` into `public/`, with the
  scenario, map, incident and calendar files from the fixtures, and the positions in `data/gis/positions/` if the map import wrote
  them. Positions derived from ME-GIS stay local (design §13): every copy is gitignored, the raw layers are never
  copied, and nothing is deployed.
- `src/core/core.ts` wraps the exports in typed calls; the worker (`src/core/worker.ts`) and the golden check
  both use it. The page (`src/App.tsx`) only talks to the worker (`src/core/protocol.ts`). When a run starts, the
  worker sends the page the run's map file, and the page reads the positions for it, if there are any.
- `src/map/` draws the map: `MapView.tsx` the SVG, `geometry.ts` where things go on it, `travel.ts` the way tokens
  went and the travel days between them, `mapData.ts` the map file and positions put together, `theme.ts` the
  factions' colours, `portraits.ts` the characters' portraits (every JPEG in `portraits/`), and `initials.ts` the
  placeholders' initials.
- `src/watch/` is the watching: `pacing.ts` how long each day holds and when the clock stops, `ending.ts` the
  verdict's card and playing on after the ending, `factions.ts` the
  disposition bar and the leader's words for the faction panel (`FactionPanel.tsx`), `states.ts` a character's state in
  words ("dominated by" their dominator), `anchors.ts` a whole war's anchors by arc, with what folds under what and near ones
  first, `fate.ts` what Fate can do and the panel's words for it, and the chronicle, Fate's panel (`FatePanel.tsx`, and
  `WarAnchors.tsx` for the anchors where the odds price her points), the cards and the status panel.
- The page keeps the clock: while a run plays it asks the worker for one tick, shows it, holds, and asks for the next,
  so a placement it sends takes effect on the next tick. The worker posts the snapshot, the new chronicle entries (each
  with its kind, from the template it was written from) and what the coming days hold.
- The worker's **lookahead** is a second run of the same scenario and seed, given Fate's inputs on the same ticks and
  kept two days ahead; when Fate places or withdraws, it is played again from the start. Since a run is a pure function
  of those (ADR-0004), it tells the page which anchors are about to roll and how much the coming days matter, without
  telling it whether they fire. It looks past the run's ending only once the run has been played on past it.
