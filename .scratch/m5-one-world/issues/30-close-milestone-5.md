# 30: Close milestone 5

**Part:** 5C

**What to build:** Check the milestone's exit conditions, bring the docs in line with what was built, and close it (spec; design §15).

**Blocked by:** 24, 25, 26, 27, 28, 29, 31, 32

**Status:** ready-for-agent

- [x] Every exit check of 5A, 5B and 5C passes on the merged branch, with the slices unchanged.
- [x] A code review checks 5C against the spec and ADR-0001, 0005 and 0008, and the content against the review documents. Its fixes are made or recorded as declined.
- [x] The design, glossary and spec match what was built, with the spec's "Decided during implementation" section complete.
- [x] Milestone 4's leftovers in the spec's further notes are done or moved, each with its reason.
- [ ] Each ticket's status is `done`, and so is the spec's.

**Done (agent), 4 December 2026, but for the last box**, on branch `m5-30`, from `m5-one-world` at 0df9f31, with tickets 24 to 29, 31 and 32 merged. "Close it" means merging onto `m5-one-world`, which is the merger's. `master` is the user's.

- **The last box isn't ticked, and the status stays.** Every ticket but 29 and this one is `done`. Ticket 29's box "the user has read its chronicle" is the user's alone, so 29 stays `ready-for-agent`, and with it this ticket and the spec. The spec's new last section, "Open for the user", has it first, with the ten other questions the milestone left for the user.
- **The slices against master before milestone 5** (89080f9). `baseline/compare-slices.sh` with 500 seeds and batches of 1,000: 4,500 runs and 9 batches in 27 files, each slice without placements, with those of its golden run and with a second set. **None differ**, in output, errors or exit codes. Run before my changes and again on the final code.
- **Every exit check of 5A, 5B and 5C passes** on the final code (the checks, below). 5A's and 5B's are tests as tickets 12 and 19 left them. 5C's are the content tests of the map, the cast, the armies and the anchors against the review documents, the War's month, three months and Ring tests, the Road's reach on both seed ranges (`WarOfTheRingRoadTests`), the War's golden run in .NET and in the browser, both whole-world speed checks, and the smoke check with the War's opening weeks.
- **Code review**, by `mattpocock-skills:code-review` from 81fcd1e, ticket 12's merge, where 5A closed, to 0df9f31: tickets 24 to 29 of 5C, with 31 of 5B and 32, which merged after it. Two reviewers who had built none of it: one on the repo's standards, one on the spec, ADR-0001, 0005 and 0008, the four review documents and each ticket's recorded departures. I checked each finding in the code before acting on it.
  - **ADR-0001, 0005 and 0008**: no breach found. Every anchor of the War has its source, the War is data and the core names nothing of it, and what was built for it (`GoldenRun`, `TimedRuns`, the sighting settings, the viewer's ways, regions and faction lines) works for any scenario.
  - **Fixed**, with no change of behaviour, so no golden run or output moved:
    - The four readers of the review documents in the tests (`AnchorsList`, `ArmiesList`, `CastList` and `PlaceList`) each had their own copy of reading a section, a table's rows and the ids in a cell. They share `WarOfTheRing/ReviewDocument.cs` now, which fails on a row it can't read for all four. With a row of `armies.md` made unreadable it failed, saying which, and the row was put back.
    - The sighting settings' load errors were a theory among their runs in `SightingsInTheChronicleTests`. They're in `SightingsInTheChronicleFileTests`, as `FactionFileTests` stands beside `FactionViewTests`.
    - Four rows of `FateDataTests`' load errors named a field and no reason. Each asserts its reason now: `returns`, `withdrawal` and `early` missing, and `regenerates` not a field.
    - A sighting's news day without settings was written twice, in `SightingNews.Default` and as a literal 1 in `FactionBeliefs`. The literal reads the default now.
    - The viewer's tests listed the slices' fixtures by hand in three places (`protocol.test.ts`, `cast.test.ts` and `terrain.test.ts`). They read every fixture as the page serves them, so a new one is covered.
    - `MapView.tsx` worked out an army's side beside `travel.ts`'s `sideOfArmy`. It asks that now.
    - The spec's 5C decisions, design's stale lines (the hinge range against the tuned Road, the War's speed limit, "as the review proposed them", "fifteen or so factions") and the map's departures missing from `places.md`: see the docs, below.
  - **Declined:**
    - Whether a scenario is a folder or a file is decided in three programs, the page's list, the browser's golden script and the .NET tests' `GoldenRun`. Each reads its own layout, and sharing the rule would need a file all three read. The browser's golden check and the tests play the same runs, which shows they agree.
    - Army sightings are news again after a day whatever `newsAgainAfterDays` says. Ticket 32 decided it, and the user chose the settings for companies.
    - The reader of a scenario written twice in the tests' `WarOfTheRing.cs`: two lines, one for each way the War is read there.
    - `withdrawal` is required, which changed about ten test files. The user accepted that shape, as `early` is.
    - `newsAgainAfterDays` passes through `BeliefList.Learn` and `Learner.Learn` to `IsNews`, while `chronicled` is read in `Run`. The first is what a belief needs to know, and the second decides only what the chronicle writes, which is the run's.
    - A chain of calls in `Run.IsOfAnEnemy`: short, and in one place.
    - The viewer switches on what it follows (`Focus.kind`) in `travel.ts`, `Hud.tsx` and `MapView.tsx`, and the HUD finds the army again. There are two kinds, and each place shows something different of them.
    - `terrain.ts` names the terrains of the settings the page serves, with "open" for any other. ADR-0005 binds the core, not the page, and the page's test names any served map's terrain it doesn't know.
    - The anchors test checks that every id the review names in what an anchor needs and does is in the data, and not the other way. The review writes those as prose, which can't be read back whole, and the loader and the two-way tests of names, chances, hinges, what they follow and sources cover the anchors themselves.
    - Routes drawn as ways, initials with a king's numeral and a test that fails on an unknown terrain, as more than the spec asked: ticket 20 left ticket 28 a note that the page drew every route but `road` as no road, which the War's 16 terrains needed mended, and initials for every character were a box of ticket 28. The spec's 5C decisions now say so.
- **Docs.**
  - The spec: 5C's "Decided during implementation" is complete, by the review documents, the map, the starting world, anchors and the Ring, tuning and the checks, the viewer, and milestone 4's leftovers, each with where it's recorded. The line saying 5C's entries come with its tickets is gone. 5B's entry on the lookahead says ticket 28 needed neither idea. The further notes say what became of milestone 4's leftovers. A new last section, "Open for the user", has eleven items, each with what it is, where it's recorded and what I'd propose. The status stays `ready-for-agent` until its first is done.
  - Design §3 and §16: the Road's tuned chances leave a hinge at 95% and an anchor that follows at 75%, and whether to keep them is the user's. §5: the War's 21 factions, who is in no faction, and the snapshot's side for each character. §11: a company's side in the viewer, the faction panel for 21 factions, and no card for a verdict on the last day, as built. §14: milestone 5 as built: 142 places in 32 regions, 21 factions, 76 characters, 48 armies, 43 anchors in four arcs with ten hinges, the Road's reach, and the viewer. §16: the War's speed limit is 50 times the reference batch, and three of the Road's chances were tuned. §17: the One Ring's own corruption power.
  - The glossary gains **Terrain**, a pace as well as a kind of ground, which the design, the map and the viewer use.
  - `docs/war-of-the-ring/places.md` says where the map's recipe departs from its uncalibrated journeys, as ticket 24 recorded it: the journeys after the war are three, Gríma's is the Fangorn slice's, two reasons are longer, and what Appendix B dates at Weathertop. Linhir on 11 March is there, as ticket 24 found.
  - `web/README.md`: the character card's faction and side, and a company's side from its first member in play.
- **Milestone 4's leftovers**:
  - **Done: the snapshot gives each character's side**, the one they are on now (`Run.SideOf`), apart from their faction. In the War, Gandalf, Radagast and Gwaihir are in no faction and on the Free Peoples' side, so before this a company Gandalf led read as neutral in the viewer. `sideOfCompany` reads its first acting member's side, and the character card says "In no faction" or the faction, with the side. Tests: a company led by one in no faction, then turned by an item (`travel.test.ts`); the card's words (`states.test.ts`); and in .NET, the Ember War's Pell, in no faction, neutral at the start and on the horde's side once corrupted, with every character's side the run's (`SidesSnapshotTests`).
  - **Done: `FactionSnapshot.disposition` is gone.** A faction's leaning is its disposition toward each side, which the viewer already read. A test checks that a faction's snapshot has only its id, name, side, dispositions and leader. `Run.DispositionOf(faction)` stays, since many tests read a two-sided faction's leaning with it, and nothing else in the core does.
  - **Moved: the One Ring's own corruption power**, to design §17, for when a second item that corrupts joins it. The power only ranks the items one character holds, and the War of the Ring has one.
- **Expected files changed**: the tick-1 snapshot golden, `GoldenRuns/helms-deep.seed-1.tick-1.snapshot.json`, lost each faction's `disposition`, four lines, and gained each character's `side`, ten lines. It was edited in place and checked to be what the code writes, as JSON. No golden run, target share or pinned number changed, and the slices' output is the same to the byte.
- **Wheel of Time check**: a character's side in the snapshot is the id of a side the scenario declares, for any setting. `ReviewDocument` is in the tests and reads only the War's review documents.
- **Merge.** `m5-one-world` hadn't moved from my base (0df9f31), so there was nothing to merge.
- **Checks**, on the final code:
  - Release build with 0 warnings.
  - `dotnet test`: 2,436 passed, none skipped or failed (2,434 before), the target shares, the Road's reach and the speed checks among them.
  - Run alone, the War's speed check took 16.8 times the reference batch and the generated world's 42.3 (limit 50), and the slices' three batches of 1,000 each took about a second or less.
  - In `web/`: typecheck clean, `npm test` 92 passed (90 before), `npm run golden` 11 of 11, the War's seed 1 to its ending among them, and `npm run smoke` with all 60 checks ok. The War's opening weeks had no long task and a longest frame gap of 17 ms, on the schematic map, as this worktree has no positions file for the War. The longest gap in the whole check was Rohan and the Ents' 50 ms, as before.
  - `baseline/compare-slices.sh` with 500 seeds: 0 of 27 files differ (above).
- **For the user**: the spec's "Open for the user". Reading the War's golden chronicle closes tickets 29 and 30 and the spec. The other ten are ticket 12's four findings from 5A, ticket 29's five findings that need a rule or a reviewed anchor changed, and the Road's hinge at 95%.
