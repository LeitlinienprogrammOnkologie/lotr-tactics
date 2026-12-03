# 02: A world fast enough to tune

**Part:** 5A

**What to build:** 1,000 half-year runs of the size 1 generated world take at most 50 times the reference batch, the road to Rivendell's 1,000 runs timed just before it, in one process (P2).

**Blocked by:** 01

**Status:** done

- [x] Each speed-up is its own commit, keeps every golden run and the generated world's chronicle to the byte, and lowers a work count as well as the time.
- [x] A test checks the target as a multiple of the reference batch. It's a check of its own, so the suite's other tests don't slow it.
- [x] The report of ticket 01 is run again, and the exponents before and after are in the Done section.
- [x] If the target can't be met, the ticket stops with what was tried and the numbers, and the user chooses between a smaller world and a slower tuning loop. The target isn't loosened without them. (It is met, so there was nothing to choose, and the 50 stands.)
- [x] The slices' golden runs, target shares and speed checks, and the browser's golden-run check, pass unchanged.

**Done (agent), 3 December 2026:**

- **P2 is met: 1,000 half-year runs of the size 1 world take 41 to 45 times the reference batch**. By CPU time on this machine a run takes 16 to 22 ms where it took 3,030 (0.1 ms a day instead of 16.7), so 1,000 take **about 20 seconds**, where P2 reckoned with 5 minutes.
- **The multiple hides most of that, since the reference got faster too.** The Road's 1,000 runs take 0.4 to 0.5 s where they took 2.0 to 2.3. Against the reference as it was, the world would be at about 9 times. Two things follow:
  - **The margin is about 12 to 15%.** A later rule that costs the world more than it costs the Road eats into it, and one that costs them alike doesn't.
  - A speed-up that helps both alike gains nothing on the multiple. The Road's runs last 23 days and the world's 181, so at 50 times a day of the world costs 6.4 times one of the Road's, and only what the world does more than that of was worth doing. The Road's own parts (incidents, about a third of its day, item effects, lures, starting a run) were left alone, as faster incidents would make the test harder and no tuning faster.
- **How it went**, by CPU time, the reference just before in the same process:

  | After | Reference, 1,000 runs | World, a run | Multiple |
  | --- | --- | --- | --- |
  | Ticket 01 | 2.0 to 2.3 s | 3,030 to 3,950 ms, 4,400 MB | 1,430 to 1,760 |
  | Travel days worked out once a map | 1.2 to 1.3 s | 570 to 670 ms | 445 to 560 |
  | Detection by place and route | 1.6 to 1.8 s (a loaded machine) | 540 to 620 ms | 330 |
  | Anchors filed by place and date | 1.6 s | 430 to 500 ms | 260 to 320 |
  | Look-ups by id, member, leader and place | 1.0 to 1.2 s | 190 to 240 ms | 156 to 204 |
  | Nothing to weigh, lures, one filed anew alone | 1.2 to 1.4 s | 140 to 150 ms | 109 to 122 |
  | Cautious searches that stop, hunts | 1.0 to 1.3 s | 82 to 100 ms | 79 to 97 |
  | Ids hashed once, parties, battles by sides, kept decisions | 0.52 to 0.55 s | 41 ms, 36 MB | 74 to 80 |
  | Beliefs learned at once, the chronicle's writing | 0.44 to 0.45 s | 26 to 27 ms, 25 MB | 59 to 60 |
  | Entries in words when read, cautious ways for all runs | 0.40 to 0.44 s | 24 ms | 55 to 61 |
  | Threats kept, encounters, places taken | 0.38 to 0.44 s | 21 to 22 ms | 50 to 55 |
  | Companies at rest, knowers, lookout by place, ratings | 0.42 to 0.47 s | 19 to 21 ms, 12 MB | 45 to 49 |
  | Led armies, pulls, battle rounds, hunts by halves | 0.37 to 0.5 s | 16 to 22 ms | 41 to 45 |

  The last four speed-ups bring little each, and a single timing's noise is larger. They were measured once more at the end by the process's cycles, 8 times each in turns, a process each (cycles give a lower multiple than CPU time):

  | Commit | World, a run | Multiple |
  | --- | --- | --- |
  | 9bfbd6e, ratings kept over a side change | 82.0 Mc | 42.7 |
  | 7325124, led armies | 78.0 Mc | 41.4 |
  | f4e398d, leaders' pulls and successions | 77.6 Mc | 40.9 |
  | d7c9245, battle rounds | 72.0 Mc | 38.7 |
  | a030a88, hunts by halves | 70.9 Mc | 38.1 |
- **The counts** went from 6 to 21, as the profile kept ending in work no count saw. A new one was counted in the old code first, so its drop is measured like the others'. `WorkCounts` says what each counts. The pinned 30 days, with the chronicle's SHA-256 the same throughout (`e0924d8b...`):

  | Count | When first counted | Now |
  | --- | --- | --- |
  | Decisions | 3,842 | 905 |
  | Paths searched | 23,791 | 48 |
  | Places reached | 3,568,650 | 3,330 |
  | Pairs checked | 637,078 | 3,301 |
  | Anchors considered | 269,672 | 56 |
  | Lures weighed | 11,596 | 101 |
  | Companies and armies looked through | 2,625,970 | 13,521 |
  | Companies' factions worked out | 4.5 thousand | 178 |
  | Characters checked | 20 thousand | 431 |
  | Ids hashed | 5,196 | 162 |
  | Ratings worked out | 3.9 thousand | 94 |
  | Sides compared | 9.6 thousand | 1,650 |
  | Dispositions worked out | 428 | 286 |
  | Contests' chances worked out | 2,282 | 31 |
  | Beliefs revised | 1.2 thousand | 407 |
  | Places checked for what armies do there | 2,942 | 2,136 |
  | Factions' sides worked out | 736 | 286 |
  | Turns taken | 3,261 | 1,537 |
  | Knowers listed | 1,416 | 127 |
  | Leaders' pulls weighed | 450 | 319 |
  | Places measured for a search | 1,403 | 142 |

  - Nothing a day does was left out of the counts, but two things are worked out once for all the runs of a map or scenario and so are in none: the travel days between its places, and the ways of a cautious character where no hunter is near (a search for each place anyone with that caution goes to). As a run's counts must not depend on the runs before it, they can't be. In the test they fall before the timing, with the runs that let the compiler settle. The first run of a fresh scenario takes 0 to 5 ms more for them than the next ones, of a batch's 20 seconds.
  - Three commits only add counts (39e539c, b594fa5, d03d8c9), each before the speed-ups it measures. A few hold two or three speed-ups of one part of the day, as one didn't pay without the other, and their messages name them all.
  - **3d776e5 has the message of the commit before it**, by my mistake, and I didn't rewrite the branch for it. It is about captures: a place is looked at for who takes it only once an army has come or gone there or who is hostile has changed, 2.1 thousand places checked instead of 2.9 thousand and 1.85 thousand sides compared instead of 1.9.
- **The report again** (`CostReport`, now about 12 s), the exponents before from ticket 01. A day over half a year:

  | A day | 1x | 2x | 4x | 1x to 2x | 2x to 4x | Before |
  | --- | --- | --- | --- | --- | --- | --- |
  | CPU ms | 0.08 | 0.39 | 1.40 | 2.21 | 1.84 | 2.28, 2.25 (16.7 ms) |
  | Allocated MB | 0.07 | 0.20 | 0.58 | 1.55 | 1.55 | 2.19, 2.15 (23.8 MB) |
  | Decisions | 17.9 | 50.0 | 118.7 | 1.48 | 1.25 | 1.04, 1.01 (121.7) |
  | Paths searched | 0.68 | 2.16 | 6.20 | 1.68 | 1.52 | 1.17, 1.11 (728.1) |
  | Places reached | 47.8 | 288.5 | 1,311.8 | 2.59 | 2.19 | 2.17, 2.11 (109,215) |
  | Pairs checked | 65.8 | 175.9 | 438.8 | 1.42 | 1.32 | 2.07, 2.06 (19,030) |
  | Anchors considered | 5.0 | 11.8 | 29.5 | 1.24 | 1.32 | 2.04, 2.03 (5,033) |
  | Lures weighed | 2.9 | 2.7 | 1.8 | -0.09 | -0.59 | 0.95, 1.02 (357) |
  | Looked through | 359 | 905 | 2,210 | 1.33 | 1.29 | not counted |
  | Characters checked | 16.1 | 32.9 | 93.5 | 1.03 | 1.50 | not counted |
  | Sides compared | 40.5 | 135.5 | 260.7 | 1.74 | 0.94 | not counted |
  | Beliefs revised | 12.6 | 25.7 | 52.7 | 1.03 | 1.04 | not counted |
  | Places checked | 65.7 | 131.0 | 268.1 | 1.00 | 1.03 | not counted |
  | Turns taken | 43.5 | 93.2 | 194.8 | 1.10 | 1.06 | not counted |

  The other counts are under 100 a day at 4x. A run by length:

  | A run | Half a year | Two years | Exponent | Before |
  | --- | --- | --- | --- | --- |
  | CPU ms | 15.5 | 45.9 | 0.79 | 0.87 |
  | Allocated MB | 12.4 | 30.7 | 0.65 | 0.86 |
  | Decisions | 3,254 | 7,778 | 0.63 | 0.97 |
  | Paths searched | 123 | 124 | 0.01 | 0.86 |
  | Pairs checked | 11,976 | 29,413 | 0.65 | 0.93 |
  | Anchors considered | 910 | 8,008 | 1.57 | 0.35 |
  | Lures weighed | 519 | 1,611 | 0.82 | 0.94 |
  | Looked through | 65,369 | 169,362 | 0.69 | not counted |

  - Two more runs of it gave 0.11, 0.51 and 1.68 ms, and 0.09, 0.48 and 1.75. The exponents of the CPU time move by 0.3 from run to run, the counts by nothing.
  - No count grows with the square of the size any more but the places reached, by the few searches left on a larger map. The CPU time of seed 1 still grows with about the square. By part, over several seeds, 4x takes travel, marches and learning 10 to 11 times as long and the rest mostly 5 to 8 times: there are more contacts in a larger war (decisions, sides compared), the searches reach further, and a faction that learns something copies its whole list of beliefs, which no count sees (`BeliefsRevised` counts the revisions). At the planned size that copying is a small part of the 10% that learning takes. A world of 2x or more would want it first.
  - The report's multiple is for world run seed 1, which is cheaper than most. `WorldSpeedTests` plays 160 seeds.
- **The test** (`T/GeneratedWorlds/WorldSpeedTests.cs`) times both by the process's CPU time in 8 turns, the whole reference batch and then 20 of the world's runs, with other seeds each time. Its collection, `MeasuredAloneCollection`, runs by itself after the others. It takes about 15 s. It passed at 41 to 45 alone and within the suite, and at 44 in Debug. Both worlds are played first until the times settle (`TimedRuns.LetThemSettle`): the world's runs need more than 40 for the runtime to have compiled them for speed.
- **What was done**, by part of the day. The commits' messages have each one's counts.
  - **Paths.** `Map` works out the travel days between its places once (`MapDistances`, `CheapestWays`), in the same order of ties and the same order of adding up `decimal`s. A cautious character's ways without hunters near are worked out once a scenario (`RouteWeights`), and the map is searched only where one is near, no further than it has to be.
  - **Detection.** Everyone is filed by spot (`Spots`), only those near each other are paired, a place is asked once for all who stand there (`Lookout`), and what a company is to others is kept while its members stay as they are (`Party`).
  - **Anchors** are filed by whom they need where, and by date (`PendingAnchors`).
  - **Look-ups.** `CompanyList`, `ArmyList` and `ScenarioIndex` find by id, member, leader and place. One who moves on is filed anew alone.
  - **Decisions.** A company already where its goals lead stays with nothing to weigh, and one that nothing can move takes no turn (`RestingCompanies`). An army that stays decides again only once something it goes on has changed (`BelievedThreats`).
  - **Daily rules** (battles, captures, sway, successions, who leads an army) look only where something has changed, and those at risk in battle only where armies stand.
  - **Writing.** A day is learned at once, beliefs are sorted arrays, and a chronicle entry's date and text are put into words when first read. A run that nobody reads writes none, and most of the allocation went with them.
- **Tried and dropped**, as they lowered a count and no time that could be measured:
  - Keeping which places put no one at risk in battle: 1,718 places checked to 1,216, and 38.7 times against 38.4 before it, by cycles. Never committed.
  - Keeping what harms a faction: 2,136 places checked to 1,718, and 38.2 times against 38.1. Committed as 3685dec and taken back after the last measurement, so the two commits cancel out.
- **What is left to try**, each 1 to 3 µs of a day's 100: counting those on the ways from a place in `Spots` for the lookout, one list of believed hunters for all of a faction with the same caution, finding a company by a likely index, and arrays of beliefs changed in place. The last is the riskiest. No single part is large any more: travel takes about 30% of a day, detection 15 to 20%, learning 10%, armies' marches and battles 8% each, and encounters, sway and writing 5% each.
- **The generated world beside the planned one**, as an observation only: it has no incidents, regions, edge places or verdicts yet, so the real world's day may cost more there. I saw nothing in it that is heavier than what the spec plans, but I didn't compare it with the cast and armies of 5C's review documents.
- **Docs.** design.md §12 (the counts, and that a day does again only what something has changed), §15 (the test, until there is a whole world) and §16.
- **Expected files changed:** `generated-world.seed-1.work.txt`, its counts only. Golden runs, `golden-runs.json`, the tick-1 snapshot, target shares and speed checks pass unchanged.
- **Merges.** `m5-one-world` merged at fb45c6d, 9dcb9da, d81e78d and c51e94f (5B's close), which was still its tip at the end.
- **Checks**, at the end: `dotnet build LotrTactics.slnx -c Release` 0 warnings. `dotnet test` 2,300 passed, 0 skipped, 0 failed, speed checks included. `compare-slices.sh` with 100 seeds and batches of 1,000: 900 runs and 9 batches, none differ. In `web/`: `typecheck` clean, `test` 73 passed, `golden` 10 of 10, `smoke` passes. Besides, 666 runs were compared with `m5-one-world` at c51e94f, each day's whole snapshot, the beliefs and the chronicle: six generated worlds in five variants (as they are, with wider sight, all cautious, crowded round the item, with fast and slow armies), five of their runs over two years, one at size 2, and 150 seeds each of the slices and the Ember War. All are the same.
- **For later tickets:**
  - **A run now keeps much of a day for the next, so a rule that changes something must do it where the change is seen**: companies through `CompanyList` (`MemberChanges`, `Spots.ChangesAt`), armies through `ArmyList` (`LeaderChanges`, `SidesAt`, which is another list once an army has come or gone), states and sides through `CharacterStates` (`Version`, `Changes`), goals through `CharacterGoals` (`Rewritten`), and sides and hostility through `FactionDispositions` (`HostilityChanges`). What a class keeps, and what it follows from, is in its doc comment. A change that bypasses them shows as a moved golden run or chronicle, if you are lucky.
  - **A new reason for a company to set out, or to be looked at where it stands,** belongs in `RestingCompanies`, which says when one takes no turn. A goal that isn't a `PlaceGoal` never lets one rest. An anchor precondition that needs someone at a place and isn't `CharactersAtPlace` belongs in `PendingAnchors`.
  - **Places change owner only through `Captures`** today. An effect that changes one (milestone 6, or an anchor) must have the place looked at again there.
  - **Lasting conditions on routes** (milestone 6) change what the map and `RouteWeights` work out once. Such days need ways of their own, as those with hunters near have, and the armies' kept decisions (`BelievedThreats`) must be forgotten when one begins or ends.
  - **12, 24 to 29:** the test stands in for the whole world's until there is one. `TimedRuns` and the collection are there for that check. The cost report takes 12 s, so run it after a rule that the whole world uses. If a rule needs more than the margin, the report's counts say where it goes.
  - **A new count** is a `long` at the end of `WorkCounts` and is pinned and reported without more, as ticket 01 said. Count it in the old code first, or there is nothing to compare with.
  - **28:** the lookahead's replay from day 0 (ticket 17: 35.7 s on day 150) goes over the same days and should be much faster. I haven't measured it in the browser.
