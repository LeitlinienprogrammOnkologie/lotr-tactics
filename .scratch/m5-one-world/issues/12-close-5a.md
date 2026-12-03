# 12: Close 5A

**Part:** 5A

**What to build:** Check 5A's exit conditions, bring the docs in line with what was built, and merge it.

**Blocked by:** 01, 02, 03, 04, 05, 06, 07, 08, 09, 10, 11

**Status:** done

- [x] The slices' `run` and `batch` output is compared with master's before 5A over many seeds, with and without placements, and is the same to the byte.
- [x] A code review checks 5A against the spec and ADR-0002, 0003, 0004, 0005, 0008 and 0009. Its fixes are made or recorded as declined.
- [x] The design and glossary match what was built, and the spec's "Decided during implementation" section is started.
- [x] The whole suite, the viewer's checks and the speed check pass.

**Done (agent), 3 December 2026**, on branch `m5-12`, from `m5-one-world` at b932f92, with tickets 01 to 11 merged, beside 5B and the drafts of 20 to 23. "Merge it" means onto `m5-one-world`, which is the merger's. `master` is the user's.

- **The slices against master before 5A** (89080f9). `baseline/compare-slices.sh` with 500 seeds and batches of 1,000: 4,500 runs and 9 batches, each slice without placements, with those of its golden run and with a second set. **None differ**, in output, errors or exit codes. Run before the review's fixes and again on the final code.
- **What a run keeps from one day to the next (ticket 02).** The slices never change hostility, reach a verdict, destroy an item, change a faction's side, take live placements or play on, so their sameness says nothing of those. A throwaway generator of small rich worlds (in the scratchpad, not committed) uses all of them, and compares each run, every day, between the core just before ticket 02 (c51e94f, which works everything out again each day) and `m5-one-world`'s tip: the whole snapshot, every faction's beliefs, the rolls, every list of changes (states, sides, hostility, items, claims, captures, successions, broken armies, lures, incidents), the verdict, each character's state, side, pools and goals, and the chronicle with who knows each entry. Each world is played three times: without placements, with live placements and withdrawals as it goes, and started with those inputs and read only at its end.
  - 2,000 worlds at size 1 and 300 at size 2: 6,900 runs and 479,840 days, 103,395 of them played on, a verdict in 1,799 runs, 22,556 live inputs. Among what happened: 2,765 pairs of sides becoming hostile and 4,008 making peace, 5,184 factions joining a side and 882 falling back to neutral, 6,855 effects destroying an item, 2,044 bound characters killed, 463 items back with their makers, 6,093 who gave up and 1,080 restored, 19,628 places taken.
  - **All the same, to the byte.** I also read what ticket 02 keeps and where it is told of a change, and found nothing that changes without going through the class that keeps it.
  - **A crash older than 5A**, in both cores alike, in 5 of the 6,900 runs: a dominated character whom an anchor's `joinCompany` puts in a company on a route ends the day there, and freeing them casts the route to a place (`Domination.Free`). 89080f9 has the same code. What should happen is the user's to say (below), so it isn't fixed.
- **Code review**, by `mattpocock-skills:code-review` from 89080f9 over 5A's merges, with two reviewers who had built none of it: one on the repo's standards, one on the spec and ADR-0002, 0003, 0004, 0005, 0008 and 0009. I checked each finding in the code before acting on it.
  - **ADR-0002**: an anchor that asks whether a character holds an item (ticket 08) was known to every faction. Fixed. The drain of an item back with its maker goes by who truly holds it, as the spec asked, where ADR-0002 has hope respond to beliefs. Design §5 now says so, and it's for the user (below).
  - **ADR-0003, 0004, 0005, 0008, 0009**: no breach found. A verdict is any side's, decided by data, and a run played on is a pure function of its days played on, which ADR-0004's amendment says. No word of Middle-earth came into the core.
  - **Fixed, with a test that failed first** where behaviour changed:
    - An anchor with a `heldBy` precondition on a character is known to that character's faction, as one with `atPlace` is (`AnchorItemPreconditionTests`). No slice, Ember War or generated world anchor asks it, so no run changed.
    - A listed path that is a folder, or any file that can't be read, is a load error naming it instead of a crash (`ScenarioFolderTests`), as ticket 04 asks of every load error.
    - Doc comments that named what ticket 02 moved or gave a second overload. Built once with documentation files on, every cref in the core now resolves to one member.
    - What ticket 02 left with no caller: `FactionBeliefs.IsNews` (both) and `CompanyLists.IndexWithId` and `WithId`. `CompanyLists.CompanyOf` stays, as tests read `Run.Companies` with it.
    - `Detection.Meet` was the same rule as ticket 02's `Spots.AreSame`, and encounters now ask that. `Lookout`'s local `AddAt` hid the method of that name. `KeyedRandom`'s summary says that it keeps chances and keys.
  - **Docs fixed**: design §5 said one who gives up "stays where they are", while they go where their company goes, as ticket 07 has it. §15 said the cost report takes minutes. §14 still had the spec's speed figures.
  - **Declined:**
    - No card for a verdict condition met on the day the run ends, though design §11 gives a verdict a card. The page has never built the last day's cards: the summary opens instead, before 5A too, and it names the verdict. Ticket 28 is the place to change how a run ends on the page.
    - `AnchorEngine`'s and `SimulateTick`'s summaries say every anchor is considered and every company moves, where ticket 02 files anchors by date and lets companies rest. They say what happens, which the filing doesn't change, and `PendingAnchors` and `RestingCompanies` say how.
    - What a run keeps is told of changes by hand, in counters each class compares, and a new rule must know them all. Turning that into one scheme is more than closing 5A should carry, and the check above found nothing stale. Design §12 now says that a rule changes a run only through what keeps it, and ticket 02 lists those.
    - Smaller ones, each local and against no written standard: a loop written twice (`WriteEachOnce`), a side test beside `ActingCompany.Sides`, the `Volatile` memo written five times, ten parameters to `ScenarioFile.Precondition`, tuples for spots and threats, five places to add a work count, `PendingAnchors.Entry` a record with reference equality, a working list on `DecisionContext`, `Map.TravelDaysTo` used by tests only, three forwarding methods on `CharacterStates`, and the viewer's `mapOf` and `ending.ts` working out what the core knows too.
    - Older than 5A: `Battles` repeats `ProtectionOf` once, `ScenarioFile.Battles.cs` has a doc comment that isn't well-formed XML, and some tests' crefs and paramrefs name what isn't there (5B's among them).
- **Docs.** Design §5 (giving up, and hope from the truth for a maker's drain), §12 (a rule changes a run only through what keeps it), §14 (the speed figures) and §15 (why the cost report is asked for). The glossary needed nothing, though its **Hope** says what ADR-0002 does (below). The spec's "Decided during implementation" has 5A's subsection before 5B's, and its introduction no longer promises it.
- **Ticket 11's frame gap.** The smoke check run 8 times each at 05959d4 (`m5-one-world` before ticket 11), 76f5afd (with it) and b932f92 (the tip), in turns, on this machine: the longest gap was **50 ms in all 24 runs**, always in Rohan and the Ents. Every other part had 17 ms, the played-on part that ticket 11 adds among them, but for one part of one run before ticket 11 at 50 ms. So ticket 11 adds nothing to it, and the limit stays 100 ms. That run also failed its other check, a 66 ms long task on the page, probably as a reviewer's scripts ran beside it. The check on the final code: 50 ms.
- **The speed check**: 41.4 and 41.8 times the reference batch alone (limit 50), and it passed within the suite.
- **Expected files changed**: none. No golden run, snapshot golden or pinned number changed.
- **Merge.** `m5-one-world` had nothing that wasn't already in this branch.
- **Checks**, on the final code. Release build with 0 warnings. `dotnet test`: 2,303 passed, none skipped or failed, the target shares and speed checks among them. In `web/`: typecheck clean, `npm test` 73 passed, `npm run golden` 10 of 10, and `npm run smoke` with every check ok (52).
- **For the user to decide:**
  - **A dominated character an anchor puts in a company on a route** crashes the run at the end of that day (above, older than 5A). Either the anchor's `joinCompany` is skipped for them, as they stay where they are, or they are freed where they stand, and the `dominationEnds` entry needs a form for a route. No slice and not the Ember War does it.
  - **Hope from the truth.** The maker's drain reads who truly holds the item, as the spec asked, while ADR-0002 has hope respond to beliefs. Keep it, and amend the ADR, or drain only those whose faction believes the maker has it.
  - **One who gives up goes with their company.** Design §5 now says so, as ticket 07 built it, where it said they stay where they are. Frodo beside an active Sam is carried on.
  - **The last day's turning points** get no card, a verdict among them (declined above).
- **For later tickets:**
  - 23, 27: an anchor that names a dominated character in `joinCompany` can crash a run until the user decides.
  - 28: the last day's cards, if the user wants a verdict's card there.
