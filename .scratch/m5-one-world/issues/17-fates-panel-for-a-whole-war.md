# 17: Fate's panel for a whole war

**Part:** 5B

**What to build:** The panel groups anchors by arc, folds followers under their hinge, and places points (spec, "CLI, snapshot and viewer"; design §11).

**Blocked by:** 16

**Status:** done

- [x] Every anchor is listed from the first day, by arc, near ones first, with followers folded under their hinge and no buttons on them. Anchors with no arc, as in a single-file scenario, are one group.
- [x] A hinge has −1 and +1, "less likely" and "more likely", its source, both chances, and what a withdrawal would return. It never says how much it would move the war.
- [x] The card for Fate's moment offers only hinges.
- [x] On the slices the panel looks and works as before, checked against master's by screenshots.
- [x] `npm test` covers the grouping, folding and words, and the smoke check places on a hinge in the Ember War.

**Done (agent), 3 December 2026:**

- **Which panel** is chosen by `snapshot.fate.odds`. Without it `FatePanel.tsx` draws the slices' panel as before, and with it `watch/WarAnchors.tsx` draws the one for a whole war.
- **Grouping, folding and order** are `watch/anchors.ts` (`groupsOf`), pure functions of the snapshot's anchors and the lookahead's rolls.
  - Anchors are grouped by `arc`, and those without one are a group of their own. If that's the only group it has no heading. Otherwise each arc has a heading that folds it away, with how many of its anchors and hinges are still to come.
  - An anchor folds under the one it follows within its own arc, at any depth, whether or not that one is a hinge. **A hinge never folds**, since Fate acts on it: one that follows from another anchor, as `gandalf-seeks-erkenbrand` does, stands by itself and says "Follows …". So does an anchor that follows one of another arc, as `huorns-swallow-the-host` does.
  - Near ones first: about to roll, by days; able to roll any day; not before a later day, by that day; rolled or no longer possible. Equals keep the scenario's order. A family is as near as its head, or a follower about to roll, and once its head is done, as its followers. An arc is as near as its nearest family.
- **The core now says when an anchor can roll**, since the snapshot didn't (`Runs/AnchorProspects.cs`, `Calendar.DaysBetween`). `AnchorSnapshot` gains two fields, each left out when there's nothing to say:
  - `opens`: the tick from which its date windows, and those of the anchors it needs to have fired, let it roll, while that's still to come.
  - `passed`: it can't roll any more, because a window closed, an anchor it needs missed or can't roll either, or one that must not have fired did.
  - Both are sure and come only from dates and from what has rolled, so they tell nothing the chronicle doesn't. `passed` went beyond the order asked for: the what-ifs and dead branches would otherwise stay among "any day", and a point placed on one would be locked.
- **A hinge** has its source, its chance, "−1 less likely" and "+1 more likely". With points on it, it also says its chance now and once the early bonus counts for all of them, and from which day. With none on it there is only one chance, so it says one. The button to withdraw says "returns 2, loses 1". A button that the core would refuse is off and has the reason as its title, and so is one that would only lock a point on a hinge that can't roll any more. Nothing says how much a hinge would move the war. The words are in `watch/fate.ts`.
- **Fate's moment** offers only hinges (`momentOf`), on its card with the same two buttons. With "Stop at turning points" on, an anchor that isn't a hinge gives no warning, so the clock stops for it the day it rolls, as for any turning point without one.
- **Points lost** to withdrawals show as dashed pips and in words, in the panel and the summary, which ticket 15 had left. The slices never lose any.
- **The slices against master.** I built `master` in the scratchpad (a `git archive` of it, not a worktree, removed since) and drove both builds headless at 1600×1000 through the same clicks, seed 1 of each slice: day 0, the Fate section, a +10, every card for Fate's moment on the way, and the end. The whole side panel on day 0 and at the end, the Fate section on day 0 and after the placement, and all 10 moment cards are **equal pixel for pixel**, and so are their HTML and the days the moments came on. What differs is the map's tokens in motion, which differ between two runs of one build too, and ticket 11's "Play on".
- **A whole war's size.** A throwaway scenario in the scratchpad had the 43 anchors of `docs/war-of-the-ring/anchors.md` in their four arcs, with their dates and what they need, over the Road's world. The panel's anchors took 2,600 to 2,900 px in 30 rows, 10 of them hinges, and read well on days 0, 30, 120 and 165. The first card for Fate's moment offered Gildor's Elves, a hinge. That it offers no other anchor is checked on the Ember War, where most anchors that roll aren't hinges.
- **What a placement costs late in a whole-war-sized run: 35.7 s on day 150**, from the click until the panel shows it, in headless Edge. Measured on `GeneratedWorld` (seed 1, size 1: 150 places, 140 characters, 40 armies, 105 anchors, with the odds price added), on this branch **before ticket 02's speed**, with other agents at work on the machine, so the numbers are rough:

  | | |
  |---|---|
  | In the page, a placement on day 0 | 0.9 s |
  | On day 5 | 2.4 s |
  | **On day 150** | **35.7 s** |
  | In the page, days 0 to 150 at 8× | 174 s, 1.2 s a day |
  | Under Node through `core.ts`, a day simulated and its chronicle page read | 0.19 to 0.40 s, 0.26 to 0.28 on average (16.7 ms of CPU in .NET, ticket 01) |
  | Under Node, the lookahead replayed to day 32 | 8.5 s |
  | To day 152 | 38.4 s |
  | Under Node, a snapshot | 5 to 25 ms (the first 76 to 93), 76,000 to 83,000 characters |

  The worker posts the placement only after the replay, so the panel shows nothing for that long, and whatever is asked for meanwhile waits behind it. The page itself stayed responsive throughout, playing and placing: no long task, and no gap of more than 33 ms between frames. Playing costs two such days for each day, the run's and the lookahead's, so 4× and 8× run behind their clocks.
- **Tests.** `Snapshots/AnchorDaysSnapshotTests`, `ShireCalendarTests` (`DaysBetween`), `watch/anchors.test.ts` (grouping, folding, order), `watch/fate.test.ts` (where a point can go and why not, and the words for a hinge, its placements, its withdrawal, its arc and the price) and `watch/pacing.test.ts` (the moment). I changed 21 things in `anchors.ts`, `fate.ts` and `pacing.ts`, one at a time, and each time `npm test` failed. The smoke check reads the Ember War's panel on day 0, places −1 on the smoke at Scorchgate, reads both chances (33.3% and 26.1%) and what a withdrawal would return, takes the point back, places it again, and checks that it was spent and that Fate's moment offered nothing else. The smoke misses on seed 1 with or without the point, so the rest of the run's checks are the same.
- **Expected files changed.** `helms-deep.seed-1.tick-1.snapshot.json` gains `"opens": 2` at `dawn-at-the-hornburg` and `huorns-swallow-the-host`, and the smoke in `golden-runs.json`'s snapshot gains `"opens": 7`. No golden run changed.
- **Why the slices can't have moved.** A run reads none of it: the prospects are worked out only for a snapshot.
- **Docs.** `web/README.md` (Fate's panel, the moment, the checks, the files) and design.md §11.
- **Wheel of Time check**: it survives. Arcs, sources, what follows what, dates and the price are all the scenario's, and the days are counted on its own calendar.
- **Merge.** `m5-one-world` had nothing that wasn't already in this branch.
- **Checks.** On the tip of `m5-one-world`. Release build with 0 warnings. `dotnet test`: 2,266 passed, none skipped or failed, the target shares and speed checks among them. `baseline/compare-slices.sh` with 100 seeds and batches of 1,000: 900 runs and 9 batches, none differ. In `web/`: typecheck clean, `npm test` 71 passed, `npm run golden` 10 of 10, and `npm run smoke` with every check ok.
- **For later tickets:**
  - 28: **replaying on every placement won't do at this size** at today's speed. The cost follows the core's, so measure again once ticket 02 is in: at its target of 0.56 ms a day in .NET, day 150 would take about 1.2 s. Two ideas that I haven't tried, neither of which needs the core to copy a run: post the placement first and replay after it, or put the replay off while the anchor hasn't rolled in the lookahead, since a placement on one that hasn't can't change the days the lookahead has played. The replay is then needed before that anchor rolls, and the lookahead can't simply be given the point late, because a live `Place` is made on the run's own tick and the early bonus counts from there.
  - 28: the days cost as much: about 0.55 s each for the run and the lookahead under Node, and 1.2 s in the page at 8×, whose quiet day should take 0.19 s.
  - 28: the summary's card lists all 43 anchors. It scrolls within the stage (`.cards`), but at 1600×1000 its buttons are below the fold. The header's "Play on" is always there.
  - 27: the ten "The Ring comes to Barad-dûr" anchors share a name, so the panel lists ten rows alike. Name each for its bearer, or let nine follow the first.
  - 27: `opens` is only as good as the anchors' date windows and `fired` preconditions. An anchor that waits for someone to be somewhere, with neither, reads as "still to come", before those that have a later date.
  - 19 and 30: `priceText` in `fate.ts` says that half the points are lost on withdrawal, which is the engine's rule (ticket 15) and not in the snapshot. If that becomes scenario data, the snapshot needs it.
