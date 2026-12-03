# 11: Close milestone 4

**What to build:** Check the milestone's exit conditions, bring the docs in line with what was built, and close it (spec; design §15).

**Blocked by:** 01, 02, 03, 04, 05, 06, 07, 08, 09, 10

**Status:** done

- [x] The whole suite passes. Against master before milestone 4, the slices' golden runs, per-anchor tests, target shares on both seed ranges and speed checks are unchanged, and so is the browser's golden-run check. The only expected files that changed are the batch tally's headers, the snapshot golden's new fields and the fixtures' new paths.
- [x] The design (§4, §5, §8, §9, §10, §11, §14) and the glossary match what was built. The spec gains a "Decided during implementation" section, as milestone 3's has, recording each choice that differs from its decisions.
- [x] ADR-0002's amendment covers hostility as open to see (ticket 05). ADR-0009 still describes what was built.
- [x] A code review checks the milestone against the spec and against ADR-0002, ADR-0003, ADR-0004, ADR-0005 and ADR-0009. Its fixes are made or recorded as declined, as milestone 3's were.
- [x] Each ticket's status is `done`, and so is the spec's.

**Done (agent), 3 December 2026**, on branch `m4-11`, from `m4-sides-as-data` with ticket 10 merged.

- **Exactness against master before milestone 4** (e7a865d), on the final code apart from doc comments rewrapped afterwards. The CLI's whole output for 50 seeds of each slice, with and without Fate's placements, is the same to the byte (300 runs; 150 seeds each, 900 runs, before the three rules below). So are the reports of 5,000-run batches, with and without placements, except the sides tally of Rohan and the Ents, whose columns are now `good`, `evil`, `Neutral` with every count unchanged (ticket 08). No slice golden run changed. `golden-runs.json` and the tick-1 snapshot golden only gained lines. The target shares' bounds and the speed limits are unchanged.
- **Code review**, two reviewers with fresh context, one on the repo's standards and one on the spec and ADR-0002, 0003, 0004, 0005 and 0009. Neither found a breach of ADR-0003, 0004 or 0005.
  - **Fixed, each with a test that failed first:**
    - A scenario whose characters all start neutral, and which can corrupt one, loaded without the templates it needed and crashed when the run reached them. The loader now asks for them.
    - A corrupted companion stayed with people whose side had become hostile to the side they switched to.
    - After peace and then war between the only two sides, `run`'s closing line and the viewer's panel could show one number that was false, such as "disposition 0, evil side".
  - **Decided by the user, then built:** corruption power; allies at a battle are only those who would fight the enemy there; a character corrupted to their own side keeps serving their own faction. See the spec's "Decided during implementation".
  - **Tests added:** an envoy's rival, a worn item's signal and incident news with sides that aren't hostile (the reviewer's three mutations, which no test had caught, are now each caught), and a run-level ending test over three sides (a win, a draw, a revival).
  - **Wording and tidying:** "opposed" and "the other side" where hostility is meant, in code, tests, design §4.1 and §8 and the README; `PartHostileCompanions` and `GiveAwayToHostileSides` renamed; `SkippedEffect.Subject` says what it holds for a change of hostility; `Dispositions.BySide` removed, as nothing read it; one lookup of a declared side fewer; the two build tests on the core's names share `CompiledNames`. ADR-0006 and ADR-0009 match what was built. The glossary gains **Ally** and **Corruption power**.
  - **Declined:**
    - "Enemy" in the core. The glossary avoids it for two sides, and now says whoever someone faces in a fight is still their enemy.
    - Joining any side but the first reads as danger in the viewer, even an ally's. Ticket 10 chose it and tests it.
    - Removing `FactionSnapshot.disposition` and `Run.DispositionOf(faction)`, which would take lines out of the tick-1 snapshot golden. For milestone 5.
    - `FactionDispositions` forwarding to `Sides`, `factions` and `sides` travelling together through `ScenarioFile`, `Run.LastStandOf` taking an id, the remaining similar side lookups (their error texts differ), and members only tests read (`LastStands.HasFallen`, `Run.HostileTo`, `Run.LastStandOf`). They are judgement calls, and none is wrong.
- **Docs.** Design §4.1, §5, §8, §9, §11 and §16 and the glossary match what was built, and §10 and §14 needed no change. The spec has its "Decided during implementation" section. Ticket 10's note on corrupted characters in the viewer is corrected.
- **Checks on the final code.** `dotnet test`: 1,879 passed, none skipped (the ME-GIS layers are on this machine) and none failed. In `web/`, before the doc comments were rewrapped: `npm run typecheck` clean, `npm test` 44 passed, `npm run golden` all seven runs match, `npm run smoke` all 43 checks pass.
- **For milestone 5:**
  - The One Ring should get a corruption power of its own once there is another item that corrupts.
  - The snapshot carries no side for a character, so in the viewer a corrupted character who is in no faction reads as neutral. The whole world's cast will show it.
