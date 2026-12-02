# 12: The viewer shows dispositions, leaders and domination

**What to build:** The run snapshot and the viewer show the new politics (spec, "Run snapshot and viewer").

- **Snapshot**: it gains each faction's disposition and leader, and each dominated character's dominator.
- **Faction panel**: each faction's disposition on a bar marked at ±30 and ±60, its side and its leader.
- **Character card and Cast list**: they say "dominated by …" for a dominated character.
- **Turning points**: a change of side, a domination ending and a succession are turning points. The watch slows for them, they get cards over the map, and the anchor stop treats them like other turning points.
- **Map colours**: those that already follow side follow it as it changes.

**Blocked by:** 02, 05

**Status:** done

- [x] The snapshot's new fields serialise to JSON through the source-generated context, as the existing ones do. The tick-1 snapshot goldens are regenerated for the new fields, and nothing else in them changes.
- [x] The faction panel and the "dominated by" text show on a scenario whose dispositions move. Until ticket 13, that's a synthetic or test scenario. On Helm's Deep and the road to Rivendell they show fixed values, with nothing else changed.
- [x] The disposition bar's logic gets `node --test` tests: the position for a disposition and which threshold zone it's in.
- [x] The three new kinds of entry are turning points in the pacing, with tests alongside `pacing.test.ts`.
- [x] `npm run typecheck`, `npm test` and `npm run smoke` pass.
- [x] The web README describes the faction panel and domination.

## Comments

**Done (agent):**

- Snapshot (`src/LotrTactics.Core/Snapshots/RunSnapshot.cs`, filled in `Runs/Run.Snapshots.cs`): `FactionSnapshot(Id, Name, Side, Disposition, Leader)`, with `Disposition` from `_dispositions.DispositionOf` (an int, −100 to +100) and `Leader` from `_leaders.Of` (a character id, or null for no leader, from the start or once the line has run out). `CharacterSnapshot(Id, Name, Faction, State, DominatedBy, Will, Hope, Ratings, Items)`, with `DominatedBy` from `_states.DominatorOf` (a character id, or null; a dominated character's `State` is `subdued`). JSON: `"disposition"`, `"leader"` and `"dominatedBy"`, through the existing source-generated `RunJson` context, so nothing new was registered; null is written as `null`, not left out, as for `endedBy`. Taking a snapshot only reads, so it draws nothing.
- Golden: `tests/LotrTactics.Tests/GoldenRuns/helms-deep.seed-1.tick-1.snapshot.json` (the only tick-1 snapshot golden) gained `"disposition"` and `"leader": null` on its four factions (100, 100, −100, 100) and `"dominatedBy": null` on its ten characters, inserted by script rather than rewritten. `TheGoldenSnapshotPinsHowTheGoldenRunWithPlacementsStandsAfterItsFirstDay` compares it as JSON, and passing with only those insertions shows nothing else changed.
- Seams under test, the run (`tests/LotrTactics.Tests/Snapshots/`):
  - `RunSnapshotTests`: Helm's Deep's factions with fixed dispositions and no leaders (renamed `ASnapshotHoldsEveryFactionWithItsSideDispositionAndLeaderInTheScenariosOrder`); dispositions and sides following a dominated leader's pull on `DominationScenario` (+80, +70, then +20 and neutral); leaders following a succession on `SuccessionScenario`; a dominator named until the counsellor is moved away and the king goes free.
  - `RunJsonTests`: every tick's snapshot of a `DominationScenario` run whose disposition moves and whose dominated leader goes free reads back strictly; the new fields' JSON names and nulls.
- Viewer (`web/src/`):
  - `core/types.ts` mirrors the new fields.
  - `watch/factions.ts`: `barPosition` (0 at −100, 0.5 at 0, 1 at +100, clamped), `marks` (±30 and ±60, `joins` at ±60), `zoneOf` (`good` at +60 or more, `goodGap` from +30 to below +60, `neutral` inside ±30, `evilGap` from −30 down to above −60, `evil` at −60 or less, which matches the core's rule that +30 and −30 still hold a side), `signed` ("+80", "0", "−20"), `sideText` ("good side", "evil side", "neutral"), `leaderText` ("Led by The king, dominated by The counsellor", "Led by X" when active, "No leader").
  - `watch/states.ts`: `describe(state)` (moved here from `MapView.tsx`), `dominatorOf` and `stateText`, which gives "dominated by {name}" for a dominated character and the state's words otherwise.
  - `watch/FactionPanel.tsx`: a "Factions" section between the chronicle and Fate's panel in `App.tsx`. Each faction has its swatch, name, side and signed disposition, a bar (a `role="meter"`) with the gap zones tinted, solid marks at ±60 and dashed ones at ±30, a fill from the middle in its side's colour (grey when neutral), a needle that glides over 600 ms, and the leader's line. `data-testid="factions"`, `data-faction` per row.
  - "Dominated by": the character card's state line (`data-testid="character-state"`, and its whereabouts say "With The court", not "Held captive by"), a `.cast-note` under the name in the cast, and the hover titles on the map's circles and the status panel's members.
  - Pacing (`watch/pacing.ts`): `joinsGood`, `joinsEvil`, `fallsBackToNeutral`, `dominationEnds` and `succession` are severity 2. So they hold the day three times as long, the lookahead slows down for them, they get a day card, and `stopsFor` stops the clock for them as for any turning point other than a roll Fate was warned of. That includes a change of side an anchor's shift brings, even when its roll was warned of, as for a death an anchor brings. Tones: `joinsGood` and `dominationEnds` are hopeful (blue), the other three danger (red).
  - Map colours needed no change: the legend, trails, battle rings, foes and the fallback palette already read `snapshot.factions[].side` afresh each tick. Tests now pin it: `travel.test.ts` (a company's side and its foe follow its faction's side) and a new `map/theme.test.ts` (a slice faction keeps its own colour whatever its side; any other takes its side's colour as it changes).
- Checks: `npm test` 32 passing (21 before; 9 new for the bar, the words and the pacing, and 2 for colours and sides as they change). `npm run typecheck` is clean. `npm run smoke` passes and now also checks that Road to Rivendell's faction panel reads "The Free Peoples good side +100 No leader Mordor evil side −100 No leader" with two needles, and that no one in the cast is dominated. The longest frame gap was 19 ms, with no long task. `npm run golden`: all 4 match. `dotnet test`: 1,476 passed and 6 skipped (missing ME-GIS layers), 1,482 in all (5 new). The golden runs, target shares and speed checks are unchanged.
- Live check on a scenario whose dispositions move: a test-only scenario, kept out of the repo, on the test travel map. The king (dominated by the counsellor) leads the realm (+80, pull 15), the herald argues at the woods' grove (+40), and on 27 September an anchor has the counsellor killed by the court, with the captain next in the horde's line. It was played step by step in headless Edge, with the scenario added to the page's select by script. The panel showed the realm sliding +80, +65, +50, +35 and then +20 and neutral on 26 September, and the woods +45, +50, +55, then joining good. The king read "Led by The king, dominated by The counsellor" in the panel, "dominated by The counsellor" in the cast and "DOMINATED BY THE COUNSELLOR / With The court, at Ashford" on his card, until 27 September brought his freeing and the captain's succession: day cards for the change of side and the freeing, and the words gone. The realm and the woods have no chosen colour, so on the map and in the legend they turned grey and blue as their sides changed. Seen in headless Edge screenshots, not by a person in a visible browser.
- Docs: the web README describes the faction panel, domination, the colours that follow side, the new checks and the new files. Design §11's viewer lists the faction panel and says how a dominated character and the new entries show. The glossary is unchanged: the viewer's "turning point" for pacing predates this ticket, and §11 avoids the word.
- For ticket 13:
  - Add `'rohan-and-the-ents'` to `scenarios` in `web/src/core/protocol.ts`. Théoden shows "dominated by Gríma" from day 0, since a starting domination has no entry and the viewer reads it from the snapshot.
  - Rohan and Fangorn already have their own colours in `theme.ts`, so they keep them when they change side. Only the bar and the side text move.
  - The smoke check could play Rohan and the Ents and check that Fangorn's needle moved and that "dominated by" goes when Théoden is healed.
  - With four factions and a Fate list of about ten anchors, the right-hand panel scrolls. The faction panel sits above Fate's so that it stays near the top.
- Open:
  - The panel doesn't mark a fixed faction: the snapshot has no `fixed` field, and the ticket didn't ask for one. Add `Fixed` to `FactionSnapshot` if Fate should see that Isengard can't be swayed. That changes the golden again.
  - A day's card has room for three entries next to an anchor's roll, so on a day like 27 September above, the succession was one of "2 more in the chronicle".
