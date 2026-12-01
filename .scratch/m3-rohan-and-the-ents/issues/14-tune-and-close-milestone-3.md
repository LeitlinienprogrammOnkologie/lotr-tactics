# 14: Tune and close milestone 3

**What to build:** Batch runs tune Rohan and the Ents until the canonical end, Isengard's armies broken, is the most common but not certain. Then the milestone closes on its exit checks (spec, "Targets" and "Further Notes"; design §15). The values to tune are:

- Fangorn's starting disposition and resistance
- `sway.leaderPull`, `sway.envoyShift` and `sway.harmShift`
- the Ents' and tree-fellers' strengths
- the anchors' probabilities

**Targets**, over seeds 1–1,000 and again over 1,001–2,000, with no fate placements:

- Isengard's armies broken in 45–65% of runs, and the most common ending.
- The Hornburg falls in 15–35%.
- Time runs out in at most 30%.
- Fangorn ends on the good side in 65–85%.
- Rohan ends on the good side in at least 90%.

The user took these with the recommendations on 1 December 2026, and can revise them before tuning starts.

**Blocked by:** 08, 11, 13

**Status:** done

- [x] A batch report over both seed ranges meets the targets, and a test checks them on both.
- [x] Fate visibly moves outcomes. A test shows that lowering the Ents' march by 50 points lowers the canonical share by at least 15 points, and that lowering Théoden's healing by 50 points raises the Hornburg falling by at least 10 points.
- [x] The speed check passes: 1,000 runs in under a minute.
- [x] `docs/m3-tuning.md` records the final numbers, what was tried and the reasons, as milestones 1 and 2's tuning documents do. It includes how the Entmoot's sway splits between the hobbits and the tree-fellers.
- [x] Docs are updated:
  - design §14 gets a tuning line for the slice
  - design §16 gets the leader's pull, envoy shift, harm shift and resistance values
  - design §17 lists stall and despair from beliefs as deferred
  - the regenerated golden runs, in both .NET and `golden-runs.json`, are noted
- [x] Every exit check is an automated test, and the whole suite passes, milestones 1 and 2's included.

## Comments

**Decisions (caller, 1 December 2026):** the user delegated the picks. The spec's targets and ticket 11's anchor list are the approved starting points; every change to an anchor's probability is recorded in `docs/m3-anchors.md` and `docs/m3-tuning.md`. If tuning broke the viewer's smoke check on seed 1, the check was to move to another seed or placement rather than be loosened.

**Done (agent):**

- **Final shares** (`docs/m3-tuning.md`), no fate placements, Isengard's armies broken / the Hornburg falls / time runs out:
  - seeds 1–1,000: 49.2% / 27.8% / 23.0%, with Fangorn ending good in 77.0% and Rohan in 98.0%
  - seeds 1,001–2,000: 51.1% / 23.3% / 25.6%, with Fangorn good in 77.4% and Rohan in 98.1%
  - seeds 1–5,000: 49.9% / 26.5% / 23.5%, with Fangorn good in 77.6% and Rohan in 98.3%
  - No run ends by the ending rule. Ticket 11 left 44.3% / 37.2% / 18.5%, with Fangorn good in 98.7%.
- **Data changes** (`data/scenarios/rohan-and-the-ents.json`; no engine change, no new JSON fields):
  - Fangorn `"disposition": 42` (from 40), `"resistance": 9` (from 6).
  - `"sway": { "leaderPull": 2, "envoyShift": 15, "harmShift": 2 }` (envoy shift from 5, harm shift from 5; the pull stays 2).
  - Anchors (ticket 11 → now): `three-hunters-meet-gandalf` 0.95 → 0.98, `sarumans-host-marches` 0.95 → 0.98, `gandalf-heals-theoden` 0.9 → 0.95, `ents-march` 0.9 → 0.99, `second-battle-of-the-fords` 0.95 → 0.97, `gandalf-seeks-erkenbrand` 0.95 → 0.97, `ents-break-isengard` 0.95 → 0.99, `huorns-gather` 0.95 → 0.99, `dawn-at-the-hornburg` 0.95 → 0.97, `huorns-swallow-the-host` 0.95 → 0.99. Unchanged: `eomer-arrested` 0.9, `hornburg-stormed` 0.02, `entmoot-turns-away` 0.02.
  - The Ents (3,000, morale 100) and the tree-fellers (500, morale 60) are unchanged: neither strength moved an ending.
- **The Entmoot** is now decided by Fangorn's disposition, not by the anchors.
  - Merry wins a day's argument against resistance 9 about one day in eight and Pippin one in thirteen (about one day in five for either), and a win is worth 15.
  - From 1 March one won argument plus the felling (2 a day) brings the Ents in. On 30 February it takes both hobbits.
  - Neither source settles it alone. The felling alone stops at +58 on 7 March. The hobbits alone need two wins: 45–48% without anchors. Together: 81% without anchors, 77% with.
  - The split at the crossing: the felling 7.4 points on average, the hobbits 16.5. In 690 of 766 crossings a single argument did it, which without the felling would have needed a second.
  - Fangorn comes in by 1 March in 31%, by 2 March in 43%, and never in 23%.
  - The spec's further note ("around 1 or 2 March in most runs, but not all") can't be had together with the 65–85% target, because sway here only adds up. The tuning document explains the arithmetic and what was tried (two-argument designs gave Fangorn good in 85–91%).
- **Side effect on Rohan, for the reviewer**: the envoy shift is one value per scenario, so Gríma's won arguments now move Rohan 15. Without anchors, Rohan ends good in 0.9% of runs (66.5% at ticket 10's values): Gríma's counsel takes it out of the war. With anchors it ends good in 98%; the 2% neutral runs are exactly the runs where the three hunters never meet Gandalf. The leader's pull hardly shows now: Rohan good with anchors was 98.0% at 2 and 97.6% at 5, so it stays at 2. Design §16 and the tuning document record why.
- **Tests**:
  - New `GoldenRuns/RohanAndTheEntsTargetTests`: the five target shares on both seed ranges, the canonical end being the most common, and the two Fate checks. The Ents' march −50 takes the canonical end from 49.2% to 27.0%; the healing −50 takes the falls from 27.8% to 65.1%.
  - New `BatchSpeedTests.AThousandRunsOfRohanAndTheEntsFinishInUnderAMinute`: about 2 s in Debug, 2.7 s through the Release `batch` command.
  - New `RohanAndTheEntsCastTests.AWonArgumentMovesAFactionFifteenPointsADaysHarmTwoAndALeaderPullsTwo`, and the cast test now pins +42 and resistance 9.
  - Rewritten for the tuned values: `RohanAndTheEntsWithoutAnchorsTests`, which checks the felling alone never brings Fangorn in within the week, the hobbits alone in at most 60% and at least 20 points fewer than both together, and Gríma taking Rohan out of the war without Gandalf.
  - Tests that assumed the Ents always march by 4 March now skip runs where the Entmoot hasn't decided, and bound how many those are: `EntsMarchTests` (two), `EntsBreakIsengardTests.WhenEveryCanonicalAnchorFiresAndTheEntmootDecidesBy3MarchIsengardsArmiesAreBrokenOn4March`, and `RohanAndTheEntsHelmsDeepAnchorTests.HelpComesAtDawnOn4MarchAndWhereTheEntmootHasDecidedBy3MarchTheHostIsSwallowedThatDay`.
  - `EntsBreakIsengardTests` doesn't play a tick past a run's end. `EntsMarchTests` allows Gríma held prisoner in Treebeard's company, since he reaches Isengard on 6 March.
  - `EntmootTurnsAwayTests.WhereItFiresTheEntsSeldomMarchAndHardlyEverBefore6March` replaces "not before 5 March".
- **Golden runs**:
  - `rohan-and-the-ents.seed-1.txt` regenerated with `dotnet run --project src/LotrTactics.Cli -- run data/scenarios/rohan-and-the-ents.json --seed 1 > tests/LotrTactics.Tests/GoldenRuns/rohan-and-the-ents.seed-1.txt` from Git Bash. The healing still misses, the Entmoot comes in on 4 March, the day the Hornburg falls, and the Ents never march.
  - `rohan-and-the-ents.seed-1.placements.txt` regenerated with `--place gandalf-heals-theoden:+10@0 --place entmoot-turns-away:+30@0 --withdraw entmoot-turns-away@1 --place huorns-gather:-50@2 --place ents-march:+10@6`. The last placement moved from tick 4 to tick 6, so it still comes after its anchor rolled (now 5 March) and costs nothing. `golden-runs.json` has the new tick, and the test's placements and summary follow. The story is unchanged: the king is healed, the Huorns stay away and the siege runs to 7 March. Now the Ents break Isengard on 5 March.
  - `npm run golden`: all 6 match through the WebAssembly core.
  - Milestones 1 and 2's golden runs are unchanged.
- **Viewer**: the smoke check stays on seed 1 with the healing +20. Only Fangorn's expected start changed, "+40" to "+42", in `web/scripts/smoke.ts` (both checks and the header) and `web/README.md`. `npm run smoke` passes: Fangorn +42 → +50 neutral on days 0–4 and good on day 5, Théoden free from day 3, ended by `isengard-broken`, longest frame gap 54 ms. `npm run typecheck` is clean and `npm test` has 32 passing.
- **Docs**:
  - `docs/m3-tuning.md` (new).
  - `docs/m3-anchors.md`: the probabilities with ticket 11's in brackets, a reason in each changed section, the week in brief, the tables and the losses, and "How ticket 14 tuned them" in place of the notes for tuning.
  - Design §14: Fangorn +42 and resistance 9, the without-anchors paragraph and a tuning line.
  - Design §16: the leader's pull, envoy shift, harm shift and resistance rows, and the tuning-documents row.
  - Design §17: stall and despair from beliefs deferred.
  - The glossary needed nothing.
- **Exit checks**, each a test:
  - golden runs: `RohanAndTheEntsGoldenRunTests`, `RohanAndTheEntsFateGoldenRunTests`
  - per-anchor tests, and the anchor review list `RohanAndTheEntsAnchorReviewListTests` (ticket 11)
  - the cast test (ticket 10)
  - target shares and Fate: `RohanAndTheEntsTargetTests`
  - the speed check: `BatchSpeedTests`
  - CLI faction lines and the sides tally (ticket 08)
  - `EngineContentTests`
  - milestones 1 and 2's goldens, targets and speed checks, unchanged
- **Suite**: 1,564 passed and 6 skipped for missing ME-GIS layers, 1,570 in all, 14 of them new.
- **Left open, in the tuning document's gaps**:
  - The Entmoot decides on 1 or 2 March in under half the runs. Something arguing against the Ents (an envoy of Saruman's at the moot, harm by the good side) would let it decide early in most runs and still fail in some.
  - One envoy shift for every faction ties the Entmoot to Gríma's power over Rohan. A per-faction or per-envoy shift would untie them, a question for the full default scenario.
  - As in milestone 2, battles never break the host, so help without the Huorns always runs to the date cap. That is where most undecided weeks, and most of Rohan's losses, come from: Théoden 12.2%, Gamling 27.8%.
  - The user's review of the anchor list (ticket 11's last box) is still theirs to do, now against the tuned values.

**Code review (agent):** the two-axis review's findings, fixed on `m3/review-fixes`.

- **Behaviour**, each built test-first through the run:
  - **A freed leader brings back a faction swayed off its side** (spec "Faction leaders"). An active leader now pulls toward the side their faction *started on* (`Faction.StartingSide`); for a faction that started neutral, toward the side it's on now (`FactionLeaders.ActiveLeaderPullsToward`). Corrupted, dominated and captured leaders are unchanged. Tests: `DominatedLeaderTests.AFactionPulledToNeutralAndThenToEvilUnderADominatedLeaderComesBackToGoodOnceTheLeaderIsFreed`, `LeaderPullTests.AnActiveLeaderOfAFactionThatStartedNeutralHoldsItOnTheSideItJoined`, and a `PullingNowhere` row for a faction that started neutral, was swayed and is neutral still. Design §5, the glossary's **Pull** and ticket 04's note say so.
  - **Rohan and the Ents doesn't move.** Its golden runs, `golden-runs.json` and every share are unchanged: 49.2 / 27.8 / 23.0 on seeds 1–1,000 and 51.1 / 23.3 / 25.6 on 1,001–2,000, with Fangorn good in 77.0% and 77.4% and Rohan in 98.0% and 98.1%. Rohan never comes inside +30 before Théoden is healed, so his pull is the same under either rule, and Treebeard's Fangorn started neutral.
  - **A neutral may dominate a neutral**, since neutral is no side: `DominationFileTests.ANeutralCanDominateANeutralSinceNeutralIsNoSide`.
  - **`dominationEnds` may name `{place}`**, where the freed character stands, recorded when they go free (`Freeing.Place`): `DominationTests.TheEntryForADominationEndingCanNameThePlaceWhereTheFreedCharacterStands`.
  - **The Fate checks run on both seed ranges.** On 1,001–2,000 the Ents' march −50 takes the canonical end from 51.1% to 24.7%, and the healing −50 takes the falls from 23.3% to 61.3%.
- **Standards:**
  - Design §5 and §8 and the tests no longer call the pull a drag or a drift, and the side-change tests' anchors are "swaying", not "drifting". No other _Avoid_ word of milestone 3's terms is used in `src/`, `tests/`, `web/src` or `docs/` in its avoided sense; "the heir" is a test character's name, and "locked" is Fate's placement state.
  - ADR-0002's second amendment says a leader on a route reveals where they are making for. `DecisionContext` names the first amendment (owners, and its part on sides) and the second (a leader's whereabouts), and design §7 says the whereabouts are open to the faction's envoys.
  - The core's doc comments say a leader is killed or "leaves for good", not Middle-earth (ADR-0005).
  - Design §8 keys the envoy draw (envoy, tick, faction), as the code does.
  - `Run.cs` has master's LF endings again; its diff against master is 46 insertions and 17 deletions.
- **Smells:**
  - `Side.Signed(points)` (in `Dispositions`) replaces the side-to-sign switches in `Harm` and `Run.Sway`.
  - `ScenarioFile.StartingSideOf(character, factions)` serves the domination, army leader, capture goal and has-sides checks.
  - `WhatMovesADisposition` is worked out once, and `WithSideTemplates` takes it.
  - `WithDominationTemplate` and `WithSuccessionTemplate` call `NeededTemplate`, so their errors now name the field like the others: "templates.dominationEnds is needed, because of characters[0].dominatedBy." and "... because of factions[0].leader."
  - Renames: `Faction.Side` is `Faction.StartingSide`, `Faction.Succession` is `Faction.LineOfSuccession` (the JSON field stays `succession`), and `Battles.Round`'s `factionSides` is `sides` (its local dictionary is now `armiesOn`).
  - `TestScenario.Load` takes anchors, and `TestScenario` has `Replace` and `On`. The sway, domination, succession, side-change, leader and effect scenarios load through it in one line each, and their own copies are gone. `SideChangeScenario`'s pass-throughs (`Anchor`, `Shift`, `Army`, `Led`, `Place`, `BattleSection`) are cut, and its tests call `SwayScenario`, `ArmyScenario` and `LeaderScenario` directly.
  - `web/src/watch/factions.ts` notes that its ±100, ±60 and ±30 mirror `Dispositions.Highest`, `JoinsSideAt` and `FallsBackInside`. The snapshot is unchanged.
  - The `(CharacterStates, FactionDispositions)` pair travelled only through `ArmyLeaders`, since `Battles` and `Captures` take only the sides. `CharacterStates.SideOf(army)` reads the army's side from the sides it already holds, so `ArmyLeaders` takes the states alone.
  - The glossary defines **Harm** and **Sway phase**, each with an _Avoid_ list.
- **The spec** has a "Decided during implementation" section, one line each with a pointer.
- **Declined:** nothing.
- **Checks:** `dotnet build` is clean, and `dotnet test` passes 1,577 of 1,577 with the ME-GIS layers present (7 new). In `web/`, `npm run typecheck` is clean, `npm test` passes 32, `npm run golden` matches all 6, and `npm run smoke` passes. Milestones 1 and 2's goldens, target shares and speed checks are unchanged.
