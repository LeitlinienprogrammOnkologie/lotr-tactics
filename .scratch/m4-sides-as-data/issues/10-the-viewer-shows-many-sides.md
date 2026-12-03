# 10: The viewer shows many sides

**What to build:** The viewer reads sides and hostility from the snapshot instead of assuming good and evil (spec, "Viewer"). The slices look exactly as they do now, and the invented test world plays with three sides.

**Blocked by:** 08, 09

**Status:** done

- [x] `core/types.ts` takes sides, hostility and per-side dispositions from the snapshot. `Side` is no longer `'neutral' | 'good' | 'evil'`.
- [x] Colours: sides take colours from a palette in declaration order, the first side getting today's good colour and the second today's evil colour. Tokens, trails and the legend use them. The fixed colours per faction id stay.
- [x] The faction panel shows each faction's side, leader and leaning across the sides. For exactly two hostile sides that's today's single bar marked at ±30 and ±60. With more, it's a small bar per side marked at +30 and +60. The thresholds still mirror the core's.
- [x] The map shows a battle at a place where two hostile sides are present. Danger and the nearest foe use hostility, not the hard-coded `opposite()` in `map/travel.ts`.
- [x] A change of hostility is a turning point with a card, as a change of side is. The pacing's tones no longer depend on `joinsGood`.
- [x] With no choice of whom to follow yet, the clock follows the biggest company of the first declared side.
- [x] The scenario list includes the invented test world.
- [x] `node --test` covers the palette, the per-side bars and the battle marker. The existing viewer tests pass, and the smoke check plays all four fixtures.

**Done (agent), 3 December 2026**, picked up from the work in progress of 2 December (065c1e2), which had the sides module, the palette, the leaning, the battle marker, travel and the pacing with their tests, but not the panel, its styles or the smoke check:

- **Faction panel** (`watch/FactionPanel.tsx`). `leaningOf` decides: with exactly two sides hostile to each other **now**, the one bar as before. Otherwise (more sides, or two at peace) a small bar for each side in declaration order, marked at +30 and +60, with the number beside it. The side the faction is on is in bold, and only its bar is filled in the side's colour. The line above the panel says +60 and +30 "toward it" then.
- **Styles.** The classes `side-good` and `side-evil` are gone: the panel sets `--side` to the colour from `sideColours`, and a neutral faction has none and is drawn grey. The one bar's ground keeps its fixed blue and red, since it is only ever between the first two sides declared.
- **The per-side bars' grounds are flat blocks, not a gradient.** The first version used a gradient, and the first run drawn with it held the page up for about 117 ms, over the smoke check's 100 ms. Measured with a fresh browser for each variant, the gap went with the gradient and with nothing else. The limit was not changed.
- **`theSide`** takes a side's snapshot only, and has a test.
- **Smoke check.** It plays all four fixtures. New: Helm's Deep, seed 14 (one bar for each faction, the battle marked at the Hornburg), and the Ember War, seed 1 (a bar for each of the three sides, Quillmere moving until it joins the Crown on day 3, the card for the allies falling out and the peace with the horde on day 11, and no battle marked at Scorchgate on day 10, where the allies stand alone together, but one on day 11). Starting a run, playing it to its end and the responsiveness checks are shared helpers now, which Rohan and the Ents uses too.
- **The slices look the same.** Screenshots of the three slices were compared with master's viewer, same seeds and days, and every title and label in the panel is the same. Helm's Deep day 0 and Rohan and the Ents days 3 and 5 are identical to the pixel. Most other pages are drawn slightly differently from one run to the next by master itself, and the differences found there were of the same kind and place as master's own.
- **Docs.** `web/README.md`, and design §11 names a change of hostility among what stops the clock.
- **Checks.** `dotnet test`: 1,855 passed, none skipped (the ME-GIS layers are on this machine) and none failed. In `web/`: `npm run typecheck` clean, `npm test` 43 passed, `npm run golden` all seven runs match, `npm run smoke` all 43 checks pass (and three times before that).
- **For ticket 11:**
  - `FactionSnapshot.disposition` (toward the first side) is no longer read by the viewer, so it and `Run.DispositionOf(faction)` can go, as ticket 08 noted.
  - The viewer takes a company's side from the faction the snapshot gives its members. For a corrupted character that is the first faction on the side they switched to, so most read right. The snapshot carries no side for a character, so one who is in no faction then (a factionless one, or one who went to a side no faction is on) reads as neutral, with no foe. (Corrected by ticket 11's review.)
  - The one bar's gradient holds the page up in the same way, once, when a browser draws its first run (about 200 ms, against about 80 ms with the panel hidden). It is master's behaviour and falls before the smoke check starts watching, so it was left.
