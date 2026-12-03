# 07: The ending rule over many sides

**What to build:** The ending rule counts any number of sides: each side that falls gets its last stand, the last side standing wins, and if every side falls it's a draw (spec, "The ending rule over many sides"; design §10; ADR-0003's amendment). Today `EndingRuleCheck` loops over `[Good, Evil]` and the other side wins. Verdicts and playing on past them come with milestone 5: here, winning still ends the run.

**Blocked by:** 02

**Status:** done

- [x] Each side that has ever had an active character can fall. When it has none, its last stand opens, and anything that gives it an active character during the last stand revives it. A last stand that closes with the side still empty means the side has fallen.
- [x] When only one side that can fall still stands, it wins, with its own `wins` template. When every such side has fallen in the same tick, or a last stand closes while every other side has fallen too, it's a draw.
- [x] A side that has never had an active character can't fall. A side that gains its first one during a run can fall from then on.
- [x] The stall rule is unchanged. The end conditions come first, then the last stands, then the stall rule.
- [x] The scenario file's rule for when ending templates are needed covers any number of sides, and the error names the template.
- [x] `Run.LastStandOf` takes a side id. The batch's endings tally counts `<side id>-wins`, `draw` and `undecided`.
- [x] Three-side tests cover:
  - one side falling while two stand on
  - a revival during a last stand
  - the last side standing
  - two sides falling in one tick, leaving a winner
  - every side falling for a draw
- [x] The golden runs, target shares and speed checks pass unchanged.

**Done (agent), 2 December 2026:**

- **The rule** (`Core/Runs/LastStands.cs`, the one place it lives; `EndingRuleCheck` composes it with the stall rule). A side can fall once it has had a character in play; one no one has stood for never falls, and one that gains its first character during a run can fall from then on. Its last stand opens on the first tick it has none in play; anything that gives it one again closes the stand. A stand that has lasted `lastStandDays` with the side still empty closes, and the side **has fallen, for the rest of the run**: a fallen side that later gets a character back (an escape, a faction joining it) does not stand again. All sides' stands are opened and closed on a tick before the outcome is read, so declaration order no longer decides anything. The run ends only on a tick when some side falls: the sides that can fall and haven't fallen still stand; with none left it's a draw; with one left, it wins if it has a character in play, else it's a draw; with two or more left, **even if one is in its own last stand**, the run goes on.
- **Why "the one left wins only if it has someone in play".** That keeps two sides exact: today, when the good side's stand closes while the evil side is in a last stand that opened later, the run is a draw on that tick, not an evil win and not a wait for the evil stand. With three sides the same reading gives: the west falls while the east is in its last stand and the north stands → the run goes on (the east's stand is respected); the east then falls → the north wins if it has someone, else draw. Design §10 and the glossary's "Ending rule" and "Last stand" now say this.
- **Exactness.** A property test (`WithTwoSidesHostileToEachOtherTheRuleIsTheTwoSideRuleItAlwaysWas`) runs 2,000 random courses of two sides losing and regaining characters, for 0- and 3-day stands, against the old two-side rule kept in the test, comparing the ending, its tick and each side's `LastStandOf` every tick.
- **`Run.LastStandOf(string sideId)`** takes a side id (`KeyNotFoundException` for an unknown id). It returns the tick the side's last stand opened while it is open, and also after the side fell at its close (as before, since a run used to end on the first fall; `BattleRiskTests` reads it after an `evil-wins`). Callers in `BattleRiskTests`, `DominationTests`, `EndingRuleTests`, `SideChangeEndingTests` now pass `"good"`/`"evil"`.
- **Templates and the batch tally** needed no change: ticket 02 already made each side's win `<side id>-wins` with its own `sides[i].templates.wins`, needed for every declared side once a character is or can be put on a side (the error names `sides[i].templates.wins`, `EndingRuleFileTests`), and the batch tallies end-condition ids, then whatever `EndedBy` ids it meets (`<side id>-wins`, `draw`, `undecided`; `EndingBatchTests`). I kept "every side's `wins` is needed" rather than "only a side that can ever have a character": telling which sides a scenario can populate is ticket 03's and 06's to answer, and asking for a template too many is harmless.
- **Test seam (a deviation from the run seam).** The three-side tests (`Endings/ManySidesEndingRuleTests`) drive `LastStands` directly with a scripted set of sides in play per tick. On this branch a run cannot put a character on a third side: the loader still refuses more than two sides, and a side comes from one disposition number toward the first side (ticket 03 lifts both). They cover one side falling while two stand on, a revival during a last stand, the last side standing, two sides falling on one tick leaving a winner, every side falling for a draw, a stand closing while the only other side left is empty (draw), a side in its last stand keeping the run going, a side never stood for neither falling nor winning, a side gaining its first character mid-run, and a fallen side staying fallen.
- **Docs.** design §10, GLOSSARY (Ending rule, Last stand), and the doc comments of `EndingRule`/`EndingTemplates`. ADR-0003's amendment already says it.
- **Expected files changed:** none.
- **Checks** (after merging the `m4-sides-as-data` tip, 06f95a4, which had not moved): `dotnet test` 1,730, 1,724 passed and 6 skipped (the ME-GIS map-import tests, absent in a worktree), none failed. In `web/`: `npm run golden` all six runs match, `npx tsc --noEmit` clean, `npm test` 32 passed.
- **For later tickets:**
  - 03/04: whoever lifts the two-side load limit can add a run-level three-side ending test (three factions, one per side, characters taken or killed) on the shared three-side helper; the rule needs nothing more.
  - 05: hostility plays no part in the ending rule any more: allies are counted as separate sides, so two allied sides left standing keep the run going. If milestone 5 wants "allies left standing together win together", that is a rule change, not in this ticket.
  - 08: the endings tally needs nothing; a three-side batch will show `<side id>-wins` rows as they occur.
  - Milestone 5 (verdicts, playing on): "a fallen side stays fallen" is the choice to revisit if a fallen side should rise again in the aftermath.
