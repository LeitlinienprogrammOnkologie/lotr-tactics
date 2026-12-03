# 19: Close 5B

**Part:** 5B

**What to build:** Check 5B's exit conditions, bring the docs in line with what was built, and merge it.

**Blocked by:** 13, 14, 15, 16, 17, 18

**Status:** done

- [x] The slices' `run` and `batch` output is compared with master's before 5B over many seeds, with and without placements, and is the same to the byte.
- [x] A code review checks 5B against the spec, ADR-0004 and ADR-0010. Its fixes are made or recorded as declined.
- [x] Design §3, §4, §11 and §16 and the glossary match what was built.
- [x] The whole suite and the viewer's checks pass.

**Done (agent), 3 December 2026**, on branch `m5-19`, from `m5-one-world` with tickets 13 to 18 merged. 5A and 5B were built on that one branch, so "merge it" means there, which is the merger's. `master` is the user's. At the time 5A still lacked tickets 02 and 12.

- **The slices against master before 5B.** That's 89080f9, which is also master before 5A, so the comparison covers both. `baseline/compare-slices.sh` with 500 seeds and batches of 1,000: 4,500 runs and 9 batches, each slice without placements, with those of its golden run and with a second set. **None differ**, in output, errors or exit codes. Run before the review's fixes and again on the final code.
- **Code review**, by one reviewer who had built none of it, of the merges of tickets 13 to 18 (`b69a038`, `9dcb9da`, `4519132`, `7b30025`, `d81e78d`, `46064fe`), on the repo's standards and on the spec, ADR-0004 and ADR-0010.
  - **ADR-0004**: no breach found. The powers are the core's own functions, the strengths are summed in the order the placements are made, live and in a replay alike, an anchor's draw doesn't depend on Fate's points, and live inputs pass the check a replay makes. The browser's golden check compares a hinge's probability to the last bit.
  - **ADR-0010**: one difference. The half that a withdrawal returns isn't scenario data, and the accepted data shape has no field for it. That's the user's to decide, so neither was changed. It's an open question with a proposal in the spec's "Decided during implementation".
  - **Fixed, each with a test that failed first**, all in the viewer's words (`web/src/watch/fate.ts`):
    - With an early factor of 1, which the loader allows as no bonus, the panel said that early points "count 1 times" and that every point counted as early. Now it says nothing of a bonus.
    - A hinge that can no longer roll still gave its chances, now and once early. Now it only says that it can no longer come to pass, and its points can still be taken back.
    - The line on the price said half of the points taken back are lost. A single point is lost whole, so it now says "rounded up".
  - **Declined:**
    - The viewer works out for itself why −1 or +1 is off (the limit, the other way standing, no free point) and from which day the points count as early. That repeats rules the core has, but it only decides which buttons are off and what they say. The core still refuses what it doesn't allow, with its own reason. If the rules grow, the snapshot could carry the reasons.
    - A placement on a hinge that has rolled is refused, and not merely too late, if points spent there would keep it out if they still stood. The refusal then says to withdraw points that are spent. It comes from the one check that live inputs and replays share, it costs Fate nothing, and the page has no buttons on a hinge that has rolled. Design §3 now says that it can happen.
    - `AnchorSnapshot.passed` wasn't asked for. Without it a whole war's dead branches stay among the anchors that could roll any day, and the panel would let Fate lock points there. Kept, and recorded.
    - The signed-number format is written four times, and three test classes each put `fate` and dated anchors into `TestScenario`'s JSON by themselves. Both are small, and the second is how the suite builds scenarios.
    - The CLI's report and the snapshot each ask whether the price is `OddsPrice`. Both choose what to show, and neither holds a rule.
- **Docs.** Design §3 (what was lost, late placements that are refused, the whole budget), §11 (what an anchor folds under, what a withdrawal would return, Fate's moment) and §16 (where each number is in the data, the Ember War's values, and that the half isn't). §4 already matched. The glossary gains **Fate point**, **Fate price** and **Early bonus**, which the design and the code use. The spec has its "Decided during implementation" section, with 5B's subsection and the open question.
- **Expected files changed**: none. No golden run, snapshot golden or pinned number changed.
- **Wheel of Time check**: tickets 13 to 18 each answer it. Nothing generic was added here.
- **Merge.** `m5-one-world` had nothing that wasn't already in this branch.
- **Checks**, on the final code. Release build with 0 warnings. `dotnet test`: 2,266 passed, none skipped or failed, the target shares and speed checks among them. In `web/`: typecheck clean, `npm test` 73 passed, `npm run golden` 10 of 10, and `npm run smoke` with every check ok (52).
- **For later tickets:**
  - 12: add 5A's subsection before 5B's in the spec's "Decided during implementation", and take "5A's" out of its introduction. `compare-slices.sh` has kept the baseline's 500 seeds, so running it again with 500 is quick.
  - 27, 29: the user's answer to the open question should come before the War of the Ring's `fate` is written and tuned.
  - 28: a placement late in a whole war's run is slow to show, since the lookahead replays from day 0 (ticket 17's measurements and ideas).
  - 30: the open question must be settled before the milestone closes, since ADR-0010 and the engine differ until then.
