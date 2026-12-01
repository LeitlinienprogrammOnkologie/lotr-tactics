# 13: The viewer plays Rohan and the Ents

**What to build:** Rohan and the Ents can be picked and watched in the viewer (spec, "Run snapshot and viewer").

- It's added to the scenario list.
- The Fangorn and the Westfold positions are copied for the page by `npm run core`.
- Its places' descriptions and the new characters' portraits work as for the other slices. Treebeard and Gríma get portrait prompts in `docs/portrait-prompts.md`; the images themselves are the user's to generate.
- The shared `golden-runs.json` gains the scenario's golden runs, so the WebAssembly check covers it.

**Blocked by:** 11, 12

**Status:** done

- [x] Rohan and the Ents loads and plays in the viewer. The map draws the new places, the faction panel shows Fangorn moving through the Entmoot, and Théoden shows as dominated by Gríma until he's freed.
- [x] Characters without a portrait show their initials, as now.
- [x] `npm run golden` checks the new scenario's golden runs in the browser and matches .NET.
- [x] `npm run typecheck`, `npm test` and `npm run smoke` pass.

## Comments

**Done (agent):**

- **Scenario list**: `scenarios` in `web/src/core/protocol.ts` is now `['road-to-rivendell', 'helms-deep', 'rohan-and-the-ents']`. That was the only change the page needed. No new data shapes, snapshot fields or JSON names.
- **Positions**: `npm run core` (`web/scripts/core.ts`) already copies every `.json` in `data/gis/positions/`, so it needed no change. With `fangorn-and-the-westfold.json` copied from the main checkout into the worktree's `data/gis/positions/` (git-ignored), it reports "Map positions copied … fangorn-and-the-westfold.json, road-to-rivendell.json", and the page draws the real geography.
- **Golden runs**: `golden-runs.json` already held `rohan-and-the-ents.seed-1.txt` and `rohan-and-the-ents.seed-1.placements.txt` (tickets 10 and 11). `npm run golden`: all 6 match (8,410 bytes and 4 ticks, ended by `hornburg-falls`; 11,432 bytes and 7 ticks, ended by `out-of-time`).
- **Place descriptions** needed nothing new: ticket 09's map carries them, and the smoke check picks Derndingle and reads its description.
- **Portraits**: Treebeard and Gríma are the only characters in the scenario without one. Merry and Pippin keep the road to Rivendell's, and the rest keep Helm's Deep's, since portraits are keyed by character id. They show their initials ("T" and "G") on the map, in the cast and on their cards. Their prompts are in `docs/portrait-prompts.md` under a new "Rohan and the Ents" heading, in the existing style: a note on what the books give and what is invented, the character unnamed, distinct features first and the shared style block last. Gríma's thin beard, brown hair and plum robe keep him apart from the film's. A new "How to use them" bullet covers Treebeard coming out as a man in bark or a tree with a face. The intro now counts 27 portraits. No images were generated: save them as `web/portraits/treebeard.png` and `grima.png`, then run `npm run portraits`.
- **Seam under test**: the page in a headless browser, through `npm run smoke` (`web/scripts/smoke.ts`), after the Road to Rivendell run and on the same page. Written first and seen failing ("Rohan and the Ents is in the scenario list") before the scenario was added. It picks `rohan-and-the-ents`, seed 1, and checks:
  - On day 0:
    - the map drew 11 places, Derndingle and the Western Eaves among them
    - picking Derndingle describes it, with its ways on
    - the faction panel reads exactly "Rohan good side +80 Led by Théoden, dominated by Gríma The Free Peoples good side +100 No leader Isengard evil side −100 Led by Saruman Fangorn neutral +40 Led by Treebeard", with four needles
    - Théoden is the only cast member with a "dominated by" note ("dominated by Gríma"), and his card's state line says the same
    - Treebeard and Gríma show "T" and "G" on the map with no image, and as placeholders in the cast
  - Then Fate places +20 on `gandalf-heals-theoden` on day 0 (90% becomes 100%), and the run plays at 4× without stopping. The faction panel and the cast are read on every animation frame and kept per day. It checks that:
    - every day was seen
    - Fangorn started at "+40 neutral", took at least three values, and stayed neutral until the day it joined the good side
    - Théoden read "dominated by Gríma" in the cast, and Rohan "Led by Théoden, dominated by Gríma", on every day before he was freed, and on no day after
    - the run ended
    - there was no long task and no frame gap of 100 ms or more
  - The run it logs: Fangorn `0: +40 neutral; 1: +45 neutral; 2: +55 neutral; 3: +67 good side; 4: +76 good side`, Théoden dominated on days 0–2 and free on 3–4, ended by `isengard-broken` on 4 March. The page's "Day N" is the snapshot after the day before, so 2 March's change of side and freeing show on "Day 3 · 3 March", as for every scenario.
- **Checks**:
  - `npm run typecheck` is clean.
  - `npm test`: 32 passing, unchanged. No logic changed, so there was nothing new for `node --test`.
  - `npm run smoke`: every check passes ("The page works.").
  - `npm run golden`: all 6 match.
  - `dotnet build` has no warnings. `dotnet test`: 1,550 passed and 6 skipped (missing ME-GIS layers), 1,556 in all, unchanged.
  - The golden runs, target shares and speed checks are unchanged.
- **Seen by eye** in headless Edge screenshots, not by a person in a visible browser:
  - Day 0: Treebeard's "T" with Merry and Pippin at Derndingle; Gríma's "G" at Edoras; Théoden's card says "DOMINATED BY GRÍMA" over "With Théoden's company, at Edoras."; Fangorn's needle sits in the good gap.
  - After the healing: Rohan reads "Led by Théoden" and Fangorn "good side +67". The chronicle shows "The hold of Gríma is broken…" and "Fangorn will stand aside no longer…" tinted blue (hopeful), and the map's legend gives Fangorn "· good".
- **Docs**:
  - The web README's faction panel paragraph says what moves on Rohan and the Ents.
  - The README's map import commands include `fangorn-and-the-westfold.import.json`.
  - The README's smoke description covers the new run.
  - Design §11 names no scenarios, so it's unchanged, and so is the glossary.
- **For ticket 14**:
  - The smoke check depends on seed 1's story with the healing raised: Fangorn has to join the good side, and Gandalf has to reach Edoras. That takes the meeting at 95%, and the healing at its tuned chance +20 being at least 100%. It pins no dates and no ending. If tuning changes seed 1 so that either fails, move the smoke check to another seed, or add a placement, rather than loosen it.
  - On 2 March the day card has room for three entries next to two rolls (the healing and the Fords). The battle's entries and Éomer's escape are shown, and Fangorn joining and Théoden's freeing are among "13 more in the chronicle". They still get their severity, tint and stop. Ticket 12 noted the same squeeze.
- **Open**:
  - The Rohan run's longest frame gap is 50–67 ms (four smoke runs), against 17–18 ms for the road to Rivendell. It's under the 100 ms bar, with no long task. A diagnostic run placed it on the first day played (Day 1), when the "Day 0" beat card and the "Fate's moment" card first show over the Fangorn map. The cause wasn't traced. The bigger positions file (31 KB of rivers against 13 KB) under the cards is a guess, not a finding.
  - The map legend gives no side for a neutral faction, so Fangorn reads just "Fangorn" until it joins. That's existing behaviour (`MapView.tsx`), left as it is.
  - The main checkout's `data/gis/positions/` still has no `westfold.json` (ticket 09's note), so Helm's Deep stays schematic there.
