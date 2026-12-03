# 01: The generated world, and where a day goes

**Part:** 5A

**What to build:** A seeded generator in the tests builds a world of a given size and length, the core counts its own work, and the cost of a day is known before anything is made faster (spec, "Cost"; design §15).

**Blocked by:** None, can start immediately

**Status:** done

- [x] The generator builds a world from a seed, a size and a length: places, routes, factions on three sides, companies on the move and at home, and armies. Size 1 is about the planned world (150 places, 140 characters, 40 armies).
- [x] The core counts its work deterministically: paths searched, pairs checked, anchors considered, and whatever else the profile shows matters. A run exposes the counts. They never depend on the machine or the clock.
- [x] A test pins the counts for one fixed generated world, as a golden run pins a chronicle.
- [x] A report gives time and counts at 1×, 2× and 4× size and at 1× and 4× length, with the growth of cost as an exponent.
- [x] The Done section says where a day goes, with the share of each part, and which speed-ups ticket 02 should try first.
- [x] The slices' golden runs, target shares and speed checks, and the browser's golden-run check, pass unchanged.

**Done (agent), 3 December 2026:**

- **P2 needs the user before ticket 02 starts.** The spec reckons that 50 times the reference batch needs 4 to 5 times today's speed. Measured in one process and build, by CPU time, 1,000 half-year runs of the size 1 world take **about 3,030 s, 1,430 to 1,490 times the reference batch** (2.0 to 2.1 s). So the target is about 0.56 ms a day against today's 16.7, and needs **28 to 30 times** today's speed. Two things differ from the spec's throwaway measurement: its 7.6 ms a day had no item and no anchors (the lure alone is half of a day here, and the planned world has the Ring), and its "about 6 s" for the reference is the batch under load or in Debug. Working the paths out once a map, the largest speed-up in sight, gets to some 300 times the reference, and everything else must then get 6 times cheaper too.
- **The generated world** (`T/GeneratedWorlds/GeneratedWorld.cs`): `Load(seed, size, days)` gives a `Scenario`, parsed by `ScenarioFile.Parse` from the JSON `Texts(seed, size, days)` gives, so it tests the loader at size. Every draw is a `KeyedRandom` draw keyed by what it is for. Size 1 is 150 places on a grid with 196 routes (1.3 days on average), 15 factions (4 in the north, 4 in the heart, 4 in the south, 3 neutral, the heart hostile to the other two), 140 characters in 110 companies, 40 armies, and 105 anchors (75 journeys from place to place, 30 orders to armies). A larger size has that many times as many of everything but the one item. About 15% of companies move on a day in the first half year and about 10% later, and a fifth of the armies start on the march. A run ends on `the-last-day` after exactly `days` days, and a longer world is the same one played on. It has no incidents, no regions and no edge places yet.
- **The counts** (`C/WorkCounts.cs`): `Run.Work` is a record of `Decisions`, `PathsSearched`, `PlacesReached` (the places those searches reached, which is what a search costs), `PairsChecked`, `AnchorsConsidered` and `LuresWeighed`. The profile showed that the last three and `Decisions` are worth counting, and that nothing else was large enough. One `WorkCounter` for each run, handed on in `TickContext.Work` and `DecisionContext.Work` and passed to `Map.CostsTo`, `Map.TravelDaysTo(place, work)`, `MapDistances.TravelDaysBetween`, `Detection` and `ArmyDetection`. Nothing is on `Map` or `Scenario`, which runs share. Reading a run adds nothing (`LureGoalsOf` counts into a throwaway counter). The counts aren't in the snapshot, the batch report or the CLI.
- **Tests.** `T/Runs/WorkCountTests` (7, counted by hand on small scenarios, reading included). `T/GeneratedWorlds/GeneratedWorldTests` (7: size, seed, exact length, a longer world, the sides, and that a war goes on). `T/GeneratedWorlds/PinnedWorkTests` pins the first 30 days of the size 1 world (world seed 1, run seed 1) in `generated-world.seed-1.work.txt`: each count, the number of chronicle entries and the chronicle's SHA-256. A failing test prints the new file. It also checks that a run takes the same work whatever runs of the same scenario came before it.
- **The report** (`T/GeneratedWorlds/CostReport.cs`) is found only when the environment variable `LOTR_TACTICS_REPORT` is 1, so the suite neither waits for it nor counts it as skipped. It takes about 2 minutes today: `LOTR_TACTICS_REPORT=1 dotnet test tests/LotrTactics.Tests -c Release --filter "FullyQualifiedName~CostReport" --logger "console;verbosity=detailed"` (in PowerShell, `$env:LOTR_TACTICS_REPORT = 1` first, and unset it after). The costs a day over half a year, with the exponent from each size to the next, then those of a run by length:

  | A day | 1x | 2x | 4x | 1x to 2x | 2x to 4x |
  | --- | --- | --- | --- | --- | --- |
  | CPU ms | 16.7 | 80.7 | 382.6 | 2.28 | 2.25 |
  | Allocated MB | 23.8 | 108.4 | 482.0 | 2.19 | 2.15 |
  | Decisions | 121.7 | 249.7 | 502.0 | 1.04 | 1.01 |
  | Paths searched | 728.1 | 1,640.5 | 3,542.0 | 1.17 | 1.11 |
  | Places reached | 109,215 | 492,158 | 2,125,170 | 2.17 | 2.11 |
  | Pairs checked | 19,030 | 79,654 | 332,522 | 2.07 | 2.06 |
  | Anchors considered | 5,033 | 20,681 | 84,332 | 2.04 | 2.03 |
  | Lures weighed | 357 | 688 | 1,393 | 0.95 | 1.02 |

  | A run | Half a year | Two years | Exponent |
  | --- | --- | --- | --- |
  | CPU ms | 3,031 | 10,172 | 0.87 |
  | Allocated MB | 4,332 | 14,293 | 0.86 |
  | Decisions | 22,149 | 84,735 | 0.97 |
  | Paths searched | 132,514 | 437,153 | 0.86 |
  | Places reached | 19,877,100 | 65,572,950 | 0.86 |
  | Pairs checked | 3,463,484 | 12,534,596 | 0.93 |
  | Anchors considered | 915,927 | 1,488,278 | 0.35 |
  | Lures weighed | 64,899 | 239,143 | 0.94 |

  An earlier run of it gave 16.7, 73.9 and 330.1 ms (exponents 2.15 and 2.16), with the same counts to the digit: the CPU time of the larger worlds moves by 15% with what else the machine does. Length costs a little less than in proportion because the war quietens and the anchors are spent.
- **Where a day goes** (size 1, half a year, by the CPU cycles of a throwaway copy of the core instrumented by phase; shares held within a point or two under different loads):

  | Part | Share |
  | --- | --- |
  | Path searches, 728 a day | **82%** |
  | of which for the lures (about 170 searches, three times a day) | 50% |
  | of which for companies' goals (120) | 18% |
  | of which for armies' danger (61) and goals (35) | 9% and 5% |
  | Detection between companies | 3.4% |
  | Anchors, where a company stands about to choose (87 rolls a day) | 2.5% |
  | Detection with armies | 2.4% |
  | Companies' travel and choices otherwise | 2.3% |
  | The lures otherwise | 1.9% |
  | Battles | 1.1% |
  | Route costs, captures, sway, entries, marches and the rest | about 4% |

  Paths are 85% at size 2 and 87% at size 4. With the searches by travel days and by an army's pace kept for the map (a throwaway copy, chronicle not compared), a day took about 4 to 5 times less, 5.5 MB instead of 24. What was left: cautious travellers' searches 27% (22 a day, whose costs depend on the character and the day), detection between companies 16% and with armies 12%, anchors where a company stands 10%, companies' travel otherwise 9%, lures 5%, battles 5%, entries 3%, marches 3%, route costs 3%.
- **What ticket 02 should try first**, in this order:
  1. Travel days between places worked out once a map, for the lures, hunts, plain travellers, armies' danger and armies' paces (a pace multiplies every route's days). Keep the order of ties and the order in which the `decimal`s add up. It must be immutable once shared, and filled in advance or left out of the counts: if it is filled as runs ask, the second run of a scenario counts less, and `PinnedWorkTests` fails.
  2. The lures worked out once while nothing they read has changed, and no distance at all for a company out of range.
  3. Cautious travellers' searches shared among those with the same route costs on a day, or stopped once the place they start from is settled.
  4. Detection by place and by route instead of by pair, with each company's factions worked out once a day (they are now for every pair in sight).
  5. Anchors found by the place they need someone at, for a company about to choose. At the end of the day, only those whose dates can hold.
  6. Lookups by id in `Scenario`, `EntityKey.Of` (a SHA-256 for each draw), and the lists and contexts made anew many times a day.
- **Docs.** design.md §12 names the counts and §15 says the report is asked for. Doc comments in the files above.
- **Expected files changed:** none. Golden runs, `golden-runs.json`, the tick-1 snapshot, target shares and speed checks pass unchanged.
- **Merge.** `m5-one-world` merged at 4a19088 (tickets 03, 06, 07, 20 and 21) and at 68d5cb3 (04 and 08). One conflict, in design.md §12: the Core line is mine and the CLI line is ticket 03's. The pinned work moved with neither.
- **Checks**, after the second merge: `dotnet build LotrTactics.slnx -c Release` 0 warnings. `dotnet test` 2,025 passed, 0 skipped, 0 failed, speed checks included. `compare-slices.sh` with 100 seeds and batches of 1,000: 900 runs and 9 batches, none differ. In `web/`: `typecheck` clean, `test` 46 passed, `golden` 8 of 8, `smoke` passes.
- **For later tickets:**
  - Any ticket that changes a rule the generated world uses may move `generated-world.seed-1.work.txt`. Read its diff: a moved SHA-256 means the chronicle changed. A ticket that adds a required field or template to scenarios adds it in `GeneratedWorld.cs` (05: each character's main faction, instead of the factions' members).
  - A rule that searches paths or goes over every pair or anchor takes the counter from its context. A new count is a new `long` parameter at the end of `WorkCounts`, and is then pinned and reported without more.
  - 02: the report's multiple plays `Run.Complete` for both worlds, by CPU time. `lotr-tactics batch` and `BatchSpeedTests` also load and tally, and measure the reference at 2.6 s by the clock.
