# Milestone 5: One world

**Status:** done

Accepted by the user on 3 December 2026, with all twelve of its proposals. They are settled, and "Decided in review" lists them. The tickets are in `issues/`: 01 to 12 for 5A, 13 to 19 for 5B and 20 to 30 for 5C.

## Problem Statement

The War of the Ring exists only as three slices, each with its own map, cast and anchors, and they're now frozen test fixtures ([ADR-0008](../../docs/adr/0008-whole-world-scenarios-for-any-setting.md)). Nothing plays the war as one connected run, so what happens at Weathertop can't matter at the Hornburg. The Ring can't be destroyed or go back to its maker, and no run can be decided before it ends. Fate's rules, as settled in [ADR-0010](../../docs/adr/0010-fate-works-on-the-odds-of-hinges.md), don't exist in code.

Three facts measured on 3 December 2026 shape the plan:

- **Today's engine is too slow to tune a whole world.** On a generated world of the planned size (150 places, 141 characters, 40 armies, a fifth of them on the move, no anchors), a simulated day costs about 7.6 ms on the development machine. Cost grows linearly with length, and roughly with the square of size (exponents of 1.7 to 2.4 between steps). So 1,000 half-year runs take about 23 minutes, some 220 times the reference batch (the road to Rivendell's 1,000 runs, about 6 s).
- **A hope that runs out does nothing.** Design §5 says such a character gives up, but nothing in the engine does it. The Ring back with its maker drains hope every day, so it needs this.
- **The map layers cover most of the theatre.** ME-GIS has 785 named points. Most of the places looked up, from Hobbiton to Barad-dûm, are there, some under another name: Moria is "Khazad Dûm", Mount Doom "Mt Doom", and Minas Morgul's site "Minas Ithil". Dunharrow, Amon Hen and Beorn's house weren't found and need adding by hand.

## Solution

Split the milestone into three parts, each with its own exit checks and its own merge, as milestones 1 to 4 had:

| Part | What it delivers | Depends on |
| --- | --- | --- |
| **5A: An engine for one world** | Scenarios in folders, main factions, regions and edge places, verdicts and playing on, the Ring's missing effects, item preconditions, work counts, and a generated world fast enough to tune | Nothing |
| **5B: Fate's new rules** | Hinges, the odds price, the limit, the early bonus, the cost of withdrawing, anchors' sources, and the panel | Nothing, but it edits the anchor data and snapshot 5A also touches, so it merges after 5A's loading tickets |
| **5C: The War of the Ring's world** | The map, the starting world, the slices' anchors merged by arc, the Road's hinges, the two verdicts, and the whole world in the viewer | 5A and 5B |

Why this way:

- **Speed first.** If the world can't be made fast enough, that changes the map and cast, so it has to be known before they're written.
- **Content last.** Hundreds of characters and anchors are written once, against data shapes that no longer move. Milestone 4 came before this one for the same reason.
- **5A and 5B add no War of the Ring content.** Their proof is the Ember War and the frozen slices. Only 5C needs the user's review of content, and drafting its lists for review can start while 5A and 5B are built.

There are 12 tickets in 5A, 7 in 5B and 11 in 5C, the closing tickets included. Milestone 4 had 11.

## Decided in review

Where the design, an ADR or the grillings already decide something, it isn't listed here. The user accepted each of these as this spec proposed it.

| # | Question | Decision |
| --- | --- | --- |
| P1 | Split, or one milestone? | Split into 5A, 5B and 5C as above, in that order. Milestone 6 keeps its number |
| P2 | How fast is fast enough? | 1,000 half-year runs of the generated world in at most 50 times the reference batch, about 5 minutes here. That needs 4 to 5 times today's speed |
| P3 | May `batch` use several processes? | Yes, as an option in the CLI. The core stays single-threaded and a run stays a pure function (ADR-0004), seeds are shared out in a fixed way, and the report is the same to the byte. It doesn't count towards P2 |
| P4 | How does a scenario folder name its files? | `scenario.json` lists its other files in order. The browser can't list a directory, and a fixed order keeps runs deterministic |
| P5 | How do characters name their main faction? | `"faction"` on the character. A scenario uses that or factions' `members` throughout, never both, so the slices' data stays as it is |
| P6 | What is an edge place in play? | An ordinary place, except that no army can capture it. Armies and companies stand there and march from it |
| P7 | What happens to a run after its ending? | It stays ended for the CLI and for batches. The viewer may play on from there on request, with no ending checked again and Fate closed |
| P8 | Does giving up at zero hope apply everywhere? | Yes, for every scenario, as design §5 says. No slice's anchor lowers a hope, and incidents stop at 1, so no golden run should move. If one does, it becomes scenario data instead, off in the slices |
| P9 | Points for and against on one hinge? | Not at once. Place the other way after withdrawing |
| P10 | How does the panel know what follows a hinge? | Each anchor may name the one it `follows`. The panel folds by that, and nothing in a run reads it |
| P11 | How much of 5C's content do you review? | The place list, the cast with starting values, the army list and the anchors with their probabilities, each as a document before its data is written |
| P12 | What does "done" mean with most arcs missing? | 5C doesn't tune the war's outcome. It checks that the world runs, that Frodo reaches Rivendell in 60–75% of runs, as in milestone 1, and that the Road has Fate's reach, and it reports where runs wander or stall |

## User Stories

### Fate, the player

1. As Fate, I want one run of the whole war from 23 September 3018, so that what happens on the Road matters at the Hornburg.
2. As Fate, I want hinges with "less likely" and "more likely", their source, and their chance now and once my early points count, so that I can weigh acting early against waiting.
3. As Fate, I want taking points back to cost something after the day I placed them, so that committing early is a real gamble.
4. As Fate, I want to see every anchor from the first day, grouped by arc, with the ones that follow folded away, so that a whole war's panel stays readable.
5. As Fate, I want the war's verdict shown as a turning point and the run to play on, so that I can watch the aftermath and still spend what I have left.
6. As Fate, I want hinges on the Road where it's really won or lost, so that I can help or hinder Frodo.

### Scenario author

7. As a scenario author, I want a scenario in a folder, split by kind and arc, with an id defined twice reported with both files, so that arcs add files instead of editing one.
8. As a scenario author, I want verdict conditions in the vocabulary of preconditions, with items among them, so that a war can be decided by data.
9. As a scenario author, I want an item that can be destroyed only at one place, that takes bound characters and armies with it, and that strengthens its maker, so that the Ring needs no special code.
10. As a scenario author, I want each character to name their main faction and each anchor its source, so that later settings need no rewrite.

### Tuner, developer and maintainer

11. As a tuner, I want 1,000 whole-world runs in minutes, so that balancing an arc takes an afternoon, not a week.
12. As a tuner, I want batches to stop at the verdict and report verdicts beside endings, so that I can see how the war is decided.
13. As a developer, I want the core's work counts pinned by a test and cost reported by size and by length, so that slowness shows up as a number that's the same on every machine.
14. As a developer, I want the slices' golden runs, target shares and speed checks to stay as they are, so that any difference shows a bug.

## Implementation Decisions: 5A, an engine for one world

### Scenarios in folders

- `data/scenarios/war-of-the-ring/scenario.json` holds the calendar, map and settings and lists the other files in order (P4): factions, characters (one file per people or faction), armies, items and anchors (one file per arc). A single-file scenario, as the fixtures are, loads as before.
- The files are read as one scenario in the listed order. An id defined twice is a load error naming both files, and every load error names the file it's in.
- An anchor's arc is its file's, named in the file.

### Main factions, regions and edge places

- A character may name their `faction` (P5). A faction's members are then in the scenario's order of characters. Everything that reads a faction's members or a character's faction is unchanged.
- A map may declare `regions`, each with an id and a name. If it does, every place names exactly one. A place may be an `edge` place (P6).
- The map import recipe takes regions and edge places.

### Giving up at zero hope

- A hope that runs out makes an active character give up, with its own entry, as a will that runs out corrupts (P8).

### Items

- **Restricted destruction**: a `destroyItem` effect applies only where the item may be destroyed, and is skipped and noted anywhere else.
- **Bound**: when the item is destroyed, its bound characters are killed for good, and the armies of its bound factions lose morale by an amount in the data.
- **Returned to maker**: while the maker holds the item, their faction's armies gain strength and morale once, and the hope of every character on a side hostile to the maker's falls each day. The rates are scenario data.
- New anchor preconditions: an item has been destroyed, and an item is held by a character or by someone on a side.
- The invented test world gains an item with these effects, and a run in which it is destroyed and one in which it comes back to its maker.

### Verdicts

- A scenario may declare `verdicts`, each with an id, the side it decides for, conditions from the preconditions' vocabulary, and its template.
- They are checked once a day after the sway phase (design §8) and before the end conditions and the ending rule. The first in scenario order whose conditions hold is recorded, once, as a turning point known to every faction.
- If the ending rule leaves one side standing before any verdict condition has held, it records a verdict for that side.
- The run plays on to its ending, under the same rules. Fate can still place while it does. After its ending, the viewer may play on (P7).
- `batch` stops each run at its verdict unless asked for the aftermath, and its report gains a verdicts table. `run` prints the verdict and plays to the ending.
- The snapshot carries the verdict. A scenario without verdicts behaves as before.

### Cost

- The core counts its own work deterministically: paths searched, pairs checked, anchors considered, and the like. A test pins the counts for a fixed generated world.
- A generator in the tests builds a world of a given size and length from a seed. Cost is reported at 1×, 2× and 4× size and at 1× and 4× length, as exponents.
- **Find where a day goes before changing anything.** Each speed-up then keeps every golden run, and lowers a work count as well as the time. Likely candidates, to be confirmed: searching paths anew for each company and army every day, and checking every pair of companies for detection.
- Exit: P2's target, as a multiple of the reference batch timed just before it (design §15). If it can't be met, the milestone stops for the user to choose between a smaller world and a slower tuning loop.

## Implementation Decisions: 5B, Fate's new rules

All from design §3 and ADR-0010.

### Data

- `fate` gains a price. Scenarios that give `costPer10Points` keep percentage points and none of the new rules. The other shape:

```json
"fate": { "budget": 12, "odds": { "perPoint": 2, "limit": 4, "early": { "days": 30, "factor": 1.5 } } }
```

- An anchor gains `hinge` (false if left out), `source` (needed in a scenario with the odds price) and `follows` (P10). With the odds price, a placement on an anchor that isn't a hinge is refused with the reason, and a hinge at 0% or 100% is a load error.

### Rules

- A placement is a whole number of points, for or against. Its strength is the points times the early factor if it has stood for the early days when the hinge rolls, and the hinge's odds are multiplied by `perPoint` to the power of the summed strengths. Strength is one product, so a weight of fate can join it.
- The limit counts points placed, before the bonus. Points for and against don't stand together on one hinge (P9).
- A withdrawal returns in full the points placed that day, and half of the rest it takes back, rounded down. The account shows what was lost.
- Powers are worked out with the core's own exponentials and logarithms, so native and WebAssembly runs agree (ADR-0004).
- The invented test world moves to the odds price. Its six anchors all have a probability of 1, so none can be a hinge, and it gains a hinge of its own. Its golden run changes with that, and is regenerated and reviewed.

### CLI, snapshot and viewer

- `--place hinge:+2@5` means two points with the odds price, and percentage points on the slices. The usage says which.
- The snapshot's anchors gain the hinge flag, source, arc and what they follow, and for a hinge its chance now and once the early bonus counts.
- The panel shows every anchor grouped by arc, near ones first, with followers folded under their hinge and no buttons. A hinge has −1 and +1, and shows its source, both chances, and what a withdrawal would return. On the slices the panel stays as it is.

### Reach

- A test helper takes a scenario, an arc's main outcome and a list of placements, and checks the shift over both seed ranges. 5C uses it for the Road. The whole war's 40% waits until every arc is written.

## Implementation Decisions: 5C, the War of the Ring's world

### The map

- `data/maps/war-of-the-ring.json`, imported from ME-GIS by a recipe, with about 150 places in named regions and Harad, Rhûn and Umbar as edge places. The slices' places keep their ids, and one place has one id.
- Travel times are calibrated to Appendix B's dated journeys as before (design §5): the slices' journeys, and those of the Fellowship from Rivendell to Amon Hen, Frodo and Sam to Mount Doom, the Grey Company by the Paths of the Dead, and the ride to Minas Tirith. The recipe records each journey's source.
- Committed files hold no coordinates (design §13).

### The starting world, 23 September 3018

- Every faction, with Dunland its own; every character who acts in Appendix B in 3018–3019, leads a faction or an army, or is a named monster; every army, holding its home unless canon has it on the move. Each being has one id: Strider and Aragorn become `aragorn`.
- Values as they stand on the date: Théoden is already under Gríma's counsel, and Boromir is on his way to Rivendell.
- **Nothing appears from nowhere.** The Ents, the Huorns, the éoreds and the Westfold's men start as armies holding their homes. The slices' anchors that added them become orders that rewrite their goals.

### Anchors

- The slices' anchors, merged with one set of ids and split into files by arc, each with its source, and each marked as a hinge or not.
- **The Road's missing hinges**: Gildor's Elves in the Shire, Bombadil in the Old Forest, and the decoy beds at Bree.
- Most of the chain from the Ford of Bruinen to Fangorn is still missing (design §14), so runs wander after Rivendell. P12 says what is checked instead.

### Verdicts and tuning

- The Ring destroyed decides for the Free Peoples' side, and the Ring held by Sauron decides for his.
- The Road's arc keeps the spirit of milestone 1's targets: Frodo reaches Rivendell in 60–75% of runs without Fate, and 3 points well spent move that by 10–20 percentage points either way.
- `docs/war-of-the-ring-tuning.md` records what was tried, and where runs wander or stall, for the arcs that follow.

### The viewer

- The War of the Ring leads the scenario list, with the slices and the Ember War after it.
- Panning, zooming and clicking a company to follow it exist. What's new is following an army, region names when zoomed out, a faction panel that holds fifteen or so factions, and the verdict's card and playing on.
- The smoke check plays the opening weeks, with the same limits on long tasks and frame gaps.

## Testing Decisions

- **One seam: the run**, as in milestones 1 to 4, plus the CLI through `Program.Run` and the viewer's own tests. The map import has its own tests.
- **The slices don't move**: golden runs, target shares, speed checks and the browser's golden-run check, on every ticket. Before 5A and 5B merge, their `run` and `batch` output is compared with master's over many seeds, as milestone 4's was.
- **The invented test world** gains a case for each generic mechanic: verdicts, the item effects, giving up, main factions, regions, hinges and the odds price.
- **Every new mechanic answers the Wheel of Time check** in its ticket, in a line or two (ADR-0008, amended).
- **5C**: content tests (every id unique, every being in one place, every anchor with a source, no name of a place or person missing from the review documents), a golden run, and the world's speed check.

## Out of Scope

- Incidents on the new map, and the rule primitive (milestone 6).
- The arcs' content beyond the Road's hinges, and factions choosing their armies' goals.
- Weight of fate, memberships beyond the main faction, and what makes a world evolve within a war (design §17).
- Anchors written for roles (milestone 6).
- Any second setting.
- Tuning the Ring's destruction to 10–15%, and Fate's 40%, which need every arc.

## Further Notes

- **Order of work.** 5A: the generator and the profile first, then the loading and data shapes, then items and verdicts, with the speed-ups as the profile shows them. 5B after 5A's loading tickets. 5C's review documents (P11) can be drafted from the start, and its data is written once 5A and 5B are merged.
- **The speed figures** come from a throwaway generator, on one machine, with no anchors and no items. The generator in the tests replaces it, and its figures replace these.
- **ADRs.** Verdicts and playing on are in ADR-0003's amendment, the folder layout in design §2, and Fate in ADR-0010. P3 amends ADR-0004. No other new ADR is foreseen.
- **Milestone 4's leftovers** that belong here: `FactionSnapshot.disposition` can go, the One Ring gets a corruption power if a second item that corrupts joins it, and the snapshot could carry a character's side, so that a corrupted character in no faction doesn't read as neutral in the viewer. Ticket 30 did the first and the third, and moved the second to design §17, since the War of the Ring has one item that corrupts ("Decided during implementation", 5C).

## Decided during implementation

Where building the milestone settled something this spec left open, or chose differently from it. Each points to where it's recorded.

### 5A, an engine for one world

The data:

- **A listed file holds only lists**: `factions`, `characters`, `companies`, `items`, `places`, `armies` and `anchors`, in any mix. Sides, templates, end conditions, verdicts and the settings stay in `scenario.json`, whose own lists come first (ticket 04, design §2).
- **An arc is a name to show, not an id.** A file with anchors must give its `arc`, two files may give the same one, and an anchor written in `scenario.json` has none (ticket 04, glossary).
- **The Ember War stays one file.** The tests split it into a folder and check that it plays the same to the byte, so there's no second copy to keep in step. The browser asks the core which files to fetch (`ScenarioFile.References`) (ticket 04).
- **A path that can't be read**, such as a listed folder, is a load error naming it (ticket 12).
- **Any `members`, even an empty one, or any `faction` counts as using that form.** A scenario that uses neither has factions without members. The generated world kept `members` (ticket 05, design §5).
- **Regions are geography only.** No rule reads them yet, an empty `regions` declares none, and a region may have no places. The viewer reads them from the map file, so the snapshot didn't change (ticket 06).
- **Restricted destruction is an item effect**, `{ "kind": "restrictedDestruction", "place" }`, not the field the notes suggested, as ADR-0005 has an item's effects in a list. An item has one at most (ticket 08, design §5).

The rules:

- **An edge place keeps the owner the scenario gives it.** A capture goal on one is refused wherever goals are read, those an anchor adds or rewrites among them. Reach, hold and protect goals load, and an `ownedBy` end condition or a `placeOwned` precondition may still name one (ticket 06, design §9).
- **Will comes before hope**, and no one both corrupts and gives up on one day. A subdued character with no hope left gives up once free (ticket 07, design §5).
- **One who gives up stays in their company**, with what they carry, and goes where companions who act take it. An anchor restores them only by raising their hope too, which the format says and no load error checks (tickets 07 and 12, design §5).
- **An item is where its holder's company stands**, at no place on a route or with a killed holder. No one holds a destroyed item, and a holder counts in any state (ticket 08).
- **An anchor that asks whether a character holds an item is known to that character's faction**, as one that asks where characters are (ticket 12).
- **An item is back with its maker only once it has passed to them during the run.** A maker who holds it from the start gets neither the gain nor the drain until they have lost it and hold it again. The gain comes once a run, and the drain every day they hold it (ticket 09, design §5).
- **A morale broken outside battle** does nothing until the army's next round of battle, as `adjustArmy` already did (ticket 09).
- **Bound effects settle at once**: the characters die first, in the scenario's order and captives too, then the armies lose morale, down to 0 (ticket 09).

Verdicts and playing on:

- **Verdicts are written only in `scenario.json`**, with the conditions of anchors' preconditions, `fired` and `armyAt` among them, and are checked by the same test (ticket 10).
- **They're checked after the sway phase**, so a verdict sees the day's captures and changes of side, which anchors see only the next day (ticket 10, design §8 and §10).
- **The ending rule's verdict has the ending's id and no entry of its own.** It's recorded only in a scenario that lists verdicts, and a draw, an undecided run or an end condition gives none (ticket 10, design §10).
- **Verdict conditions are still checked while a run is played on**, so a war that ended undecided can be decided then. Only endings and Fate are switched off (ticket 11, design §10).
- **A run is played on a number of days, which is one of its inputs**, so it stays a pure function of them (ticket 11, ADR-0004 amended, glossary).

Cost and speed:

- **The spec's speed figures were too low.** 1,000 half-year runs took about 50 minutes, 1,430 to 1,490 times the reference batch, so P2 needed 28 to 30 times the speed, not 4 to 5 (ticket 01). Ticket 02 brought them to 41 to 45 times, about 20 seconds. The reference got faster too, so the margin is about 12 to 15%, and there was nothing for the user to choose (ticket 02, design §14).
- **`WorldSpeedTests` times both by CPU time**, in 8 turns of the whole reference batch and 20 of the world's runs, 160 seeds in all, once both have settled and the other tests have finished (ticket 02, design §15).
- **The counts are on `Run.Work` only**, 21 of them. What is worked out once for a map or a scenario is in none, so a run's counts never depend on the runs before it. The cost report is asked for with `LOTR_TACTICS_REPORT=1` (tickets 01 and 02, design §12 and §15).
- **A day does again only what something has changed**, so a rule changes companies, armies, states, sides, goals and dispositions only through the classes that keep them. Ticket 02 lists them (ticket 02, design §12).
- **Speed-ups that lowered a count and no time that could be measured were dropped** (ticket 02).

The CLI, the snapshot and the viewer:

- **`batch --processes`** shares the seeds out and adds no tallies itself: the runs come back in seed order and are reported as one, so the report is the same to the byte (ticket 03, design §12).
- **`batch --aftermath`** plays each run to its ending. Without it, the endings gain a row for runs stopped at their verdict, and a table of verdicts follows (ticket 11, design §12).
- **`run` prints a `Verdict:` line only for a scenario with verdicts**, and the snapshot leaves out `verdict` and `daysPlayedOn` while they're empty, so the slices' JSON didn't change (tickets 10 and 11).
- **The ending rule's verdict has no card**, as it has no entry, and the summary says it. Nor does a verdict condition met on the day the run ends, as the summary opens before that day's cards (tickets 11 and 12).

### 5B, Fate's new rules

The data:

- **A budget with the odds price is a whole number.** Placements are whole points, so a half could never be spent (ticket 13).
- **`hinge`, `source` and `follows` are allowed with the percentage price too**, and none is needed there, even for a hinge at 0% or 100%. They say what the anchor is, not what Fate pays, so a scenario can be tried with either price without rewriting its anchors (ticket 13).
- **`follows`** must name one of the scenario's anchors, in any of its files, and never go round in a circle. It need not name a hinge, and a hinge may follow an anchor too (ticket 13).
- **An early factor of 1** is allowed, and is no bonus (ticket 13). The panel then says nothing of one (ticket 19).

The rules:

- **A placement keeps its `shift`**, which means whole points with the odds price, so the inputs, `golden-runs.json` and the browser's exports keep their shape (ticket 14).
- **A placement made too late can be refused.** What Fate gives a run is checked as if no anchor ever rolls, as before, so the limit, and points for and against not standing together, count points already spent on a hinge. Live placements go through the same check, so that a run's inputs always replay it (tickets 14 and 15, design §3).
- **A placement that's withdrawn counts as refunded**, with what it lost beside that, even a single point that's lost whole. The half is worked out over all the older placements together, and an odd point is put down to the first of them (ticket 15).
- **The share that a withdrawal returns is scenario data**, as ADR-0010 has every number of Fate's: `"withdrawal": { "returns": 0.5 }` in `fate.odds`, the share from 0 to 1 that comes back of the points placed on an earlier day, rounded down over all of them together, and needed as the other fields are. Ticket 15 had made it a half in `OddsPrice`, since the data shape had no field for it. The user accepted this spec's proposal to make it data on 4 December 2026, before 5C writes the War of the Ring's `fate`. The snapshot's `fate.odds` carries it, so the panel and the CLI's usage read it instead of repeating the half, and the Ember War returns a half, so its golden runs didn't change (tickets 15 and 31, design §3).

The Ember War:

- **It moved to the odds price with ticket 14**, not 18, since the check that native and WebAssembly runs agree needs a hinge. Of its nine anchors, two of them 5A's, eight are certain, and the ninth is its hinge, the smoke at Scorchgate, at 50% (tickets 14 and 18).
- **Its early days are 5**, not 30, as its war lasts 18 days at seed 1 (ticket 14).
- **Its golden run without placements didn't change**, since seed 1 misses the smoke. A second golden run has points on it. `golden-runs.json` pins the probability the smoke rolls at there to the last bit, and part of the snapshot, and the browser's check compares both (tickets 14 and 16).
- **It isn't tuned to an arc's reach.** Its whole war turns on one hinge, so three early points move how often the Crown wins by 28 to 31 percentage points, not 10 to 20 (ticket 18).

The CLI, the snapshot and the viewer:

- **`--place` reads a whole number for either price**, before the scenario is read. The core says what it means and refuses what the price doesn't allow (ticket 16).
- **The snapshot also says** which price applies, with all its numbers, what was lost, and what a withdrawal would return and lose, with either price. Its JSON leaves out what isn't so or isn't there, so the slices' gained only `withdrawal`, `opens` and `passed`, where they apply (tickets 15 to 17).
- **`opens` and `passed`**: "near ones first" needed more than the two days the worker looks ahead, so the core works out from which tick an anchor's dates, and those of the anchors it needs, let it roll. `passed`, that it can't roll any more, wasn't asked for. Without it the branches a run hasn't taken would stay among those that could roll any day, and a point placed there would be locked (ticket 17, design §11).
- **An anchor folds under any anchor of its own arc that it follows**, whether or not that's a hinge. A hinge never folds, since Fate acts on it, and an anchor that follows one of another arc stands by itself. Both say what they follow (ticket 17, design §11).
- **A hinge with no points on it says one chance**, since the early bonus has nothing to count for there (ticket 17).
- **Fate's moment offers only hinges**, so the clock gives no warning before any other anchor and stops once it has rolled (ticket 17, design §11).
- **The lookahead is still replayed from day 0 on every placement.** On a generated world of the planned size a placement on day 150 took 35.7 s to show, before ticket 02's speed. Ticket 28 measures it again and has two ideas to try (ticket 17). It needed neither (5C, below).

Reach:

- **`FateReach` plays each seed with the placements and without**, and can stop a run once its outcome is settled. An arc's outcome in a whole war needs that, or every run is played to its ending (ticket 18).

### 5C, the War of the Ring's world

The review documents:

- **The four review documents were accepted as proposed.** On 4 December 2026 the user accepted every proposal in the places, the cast, the armies and the anchors (`docs/war-of-the-ring/`), as written. Each now says what was decided in place of its questions (tickets 20 to 23).
- **The data departs from them only where they say so.** The content tests read their headings and tables, not the prose, so a change to the data goes with the same change to its document, and each departure below is written there too (tickets 24 to 27, 29 and 30).

The map:

- **The map is the reviewed list as it stands**: 142 places in 32 regions, three of them edge places, and 218 routes, where this spec said about 150 places. Every route's days come out as the list's trial days (ticket 24, design §5).
- **A terrain's name is also a pace**, since a route takes everyone the same days. So the later slices' `road` is `highway` here, the riders' and armies' pace, and Fangorn's `forest` is `entwood`, the Ents', while the Road keeps `road` and `forest` at the hobbits' pace. A terrain no dated journey crosses takes the recipe's `kmPerDay`, as the sea does at 60 km a day (ticket 24, design §5).
- **The list's last uncalibrated row, "the journeys after the war", is three journeys on the map**: Arwen's to the city, Théoden's funeral escort and the hobbits' way home, each with a reason of its own. Gríma's flight is the Fangorn slice's journey as it is. `places.md` says so (tickets 24 and 30).

The starting world:

- **Boromir starts at the Gap of Rohan, not Tharbad.** From Tharbad he came to Rivendell on 7 October, and from the Gap he comes on the 19th, nearer Appendix B's 24th. No start further off comes nearer, and making him wait needs an anchor (ticket 25, `cast.md`).
- **The War's sway is `{ "leaderPull": 1, "envoyShift": 15, "harmShift": 1 }`.** The pull and the harm act on every day of a war of months, not a week, so each is the smallest whole step, and a won argument still moves a faction 15, as the Entmoot's anchors count on. No trial chose between the values tried, since no faction changed side in any (ticket 25, design §16).
- **Battles take the later slices' values, a battle danger of 1 among them.** With them the review's trial battles come out again (ticket 26, design §16).
- **Which sightings the chronicle writes is scenario data**, not a change of rule. With the cast alone, more than half the War's month and nearly all its year were sightings, mostly of friends of other factions seen again, as every company searches every other, and one standing still was news again after any day its contest failed. The user chose two settings in `detection` on 4 December 2026: `newsAgainAfterDays`, how many days a faction goes without seeing a company before seeing it where it last saw it is news again, and `chronicled`, `"all"` or `"hostile"`, whether the chronicle writes sightings of every company or only of those on a side hostile to the faction that saw them. Both are optional, a day and every company as before, so the slices and the Ember War didn't change, and the War sets a week and `"hostile"`. Every sighting still renews the faction's beliefs, so a run plays the same either way, and a sighting left out isn't written for that faction, so an entry is known only to those it's written for. Army sightings were already only of enemies, and keep their day (tickets 25 and 32, design §11 and §16).

Anchors and the Ring:

- **The ten ways the Ring comes to Barad-dûr have names of their own**, one for each bearer, where the review gave all ten one name. **None follows another**, since each is one way the Ring comes there, not what comes after the first (ticket 27, `anchors.md`).
- **`gandalf-heals-theoden` gives Éomer 20 hope as it frees him.** He may have given up by then, and one freed with no hope gives up again that evening (ticket 27, `anchors.md`).
- **An anchor for a meeting of friends says so in its own sentence**, as `strider-joins-at-bree`, `glorfindels-ride` and `three-hunters-meet-gandalf` do, since the War's chronicle writes no sightings of friends (ticket 27).

Tuning and the checks:

- **Three of the Road's chances were tuned**: `gildors-elves` from 75% to 85%, `strider-joins-at-bree` from 85% to 95% and `glorfindel-clears-the-bridge` from 95% to 75%. At the review's values three points against Frodo moved his arrival by 20 to 26 percentage points, since a hinge at 85% falls to 41% with three against. Now Frodo reaches Rivendell in 65.3% of runs on both seed ranges, three points against `weathertop` raise that by 13.9 and 13.6, and three against `gildors-elves` lower it by 17.0 and 17.5. That leaves a hinge at 95%, above design §3's "about 50–85%", and an anchor that follows at 75%, where those that follow are near-certain. Design §3 and §16 say so, and whether to keep it is the user's ("Open for the user") (ticket 29, `docs/war-of-the-ring-tuning.md`, `anchors.md`).
- **The rest of the war is reported, not tuned** (P12). With no anchor to destroy the Ring, the Shadow wins in about 99% of runs: by the Nine bringing the Ring from the Road to Barad-dûr (about 35%), or by Frodo, whose will runs out in Rivendell about June 3019 (about 64%). The rest stay undecided, with someone whom no anchor sends to Mordor holding the Ring (ticket 29, the tuning doc).
- **The War's golden run is seed 1 played on to the war's ending**, 13 January 3020, read from `data/` rather than from a fixture by the CLI, by `Run.Complete` and by the browser's check in WebAssembly (ticket 29, design §15).
- **The War's speed check has the generated world's limit, 50 times the reference batch**, where design §16 had a limit to be set from a measurement. It takes 18 to 20 times (ticket 29, design §15 and §16).

The viewer:

- **Routes are drawn as the way their terrain makes**, one of seven, which this spec didn't ask for: the page drew every terrain but `road` as if it had no road. A test fails on a terrain of a served map that the page doesn't know (ticket 28, design §11).
- **More than eight factions get one line each**, grouped by side, each group folding, in a list that scrolls, and the map's legend folds away. The slices and the Ember War look as before (ticket 28, design §11).
- **Any token can be followed**, an army as a company is, and region names show once the map is zoomed out below twice the zoom that fits it (ticket 28, design §11).
- **The lookahead needs neither of ticket 17's ideas.** On the War, a placement on day 150 shows in 244 to 342 ms, and the replay from day 0 to day 150 takes 207 ms under Node. The worker lays out the map, and routes and rivers are drawn once, so the War's opening weeks have no long task and a longest frame gap of 17 ms (ticket 28).
- **The page serves `data/` beside the fixtures**, so it reads the War where the CLI does, and its build fails if two sources serve one path with different contents (ticket 28).
- **A verdict on the last day still has no card.** Ticket 28 changed nothing in how a run ends on the page, and design §11 says what happens ("Open for the user") (tickets 12, 28 and 30).

Milestone 4's leftovers:

- **The snapshot gives the side each character is on now**, as the core has it, apart from their faction. So a company the War's Gandalf leads, who is in no faction, or one whose first member an item turned, reads on its side in the viewer (ticket 30, design §5 and §11).
- **A faction's snapshot gives its leaning only as its disposition toward each side.** The single `disposition` is gone, so the tick-1 snapshot golden lost four lines as it gained the characters' ten sides. `Run.DispositionOf(faction)` stays, since many tests read a two-sided faction's leaning with it, and the CLI's report reads its form with a side (ticket 30).
- **The One Ring's corruption power waits for a second item that corrupts.** The power only ranks the items one character holds, and the War has one (ticket 30, design §17).

## Open for the user

What building the milestone found and left for the user, since it changes a rule, a reviewed anchor or what the user accepted. Each says what it is, where it's recorded, and what I'd propose. The first is done, which closed ticket 29, ticket 30 and this spec. The other ten stay open, and none of them blocks the milestone.

The milestone's close:

1. **Done, 4 December 2026: the user read the War's golden chronicle and accepted it.** Ticket 29's last box asks that the user has read seed 1's chronicle, played on to the war's ending. Only the user can tick it. Recorded in ticket 29, and the run is `tests/LotrTactics.Tests/GoldenRuns/war-of-the-ring.seed-1.txt`. I'd propose reading it with items 6 to 10 in mind, as it shows several of them, then ticking the box and setting tickets 29 and 30 and this spec to `done`. A change the reading asks for becomes a ticket of its own, which pins the golden run again deliberately (design §15).

Ticket 12's four, from 5A:

2. **A dominated character whom an anchor's `joinCompany` puts in a company on a route** crashes the run at the end of that day, as freeing them casts the route to a place (`Domination.Free`). It's older than 5A. No slice, nor the Ember War, does it, and none of the War's 3,000 runs in ticket 27 met it. Recorded in ticket 12. I'd propose skipping the effect for a dominated character, with the `effectSkipped` line, as they stay where their dominator keeps them. Freeing them where they stand would need a form of the `dominationEnds` entry for a route.
3. **Hope from the truth.** The drain of an item back with its maker reads who truly holds it, as this spec asked, while ADR-0002 has hope respond to beliefs. The War's Ring uses it: once Sauron has it, everyone on a side hostile to his loses a point of hope a day, and that is how a war the Shadow has decided comes to its ending. Recorded in ticket 12 and design §5. I'd propose keeping it and amending ADR-0002: the drain is the item's power felt in the world, not news a faction learns.
4. **One who gives up goes with their company**, with what they carry, as ticket 07 built it and design §5 now says, where it once said they stay where they are. Frodo, given up beside an active Sam, is carried on. Recorded in ticket 12, design §5 and this spec's 5A entry. I'd propose keeping it.
5. **No card for a verdict on the last day.** The ending rule's verdict, and a verdict condition met on the day a run ends, get no card, since the summary opens before that day's cards. The summary names the verdict. Recorded in tickets 12 and 28, this spec's 5A entry and design §11. I'd propose keeping it. If a card is wanted, showing the last day's turning points before the summary is a change to the viewer alone.

Ticket 29's findings that need a rule or a reviewed anchor changed, all in `docs/war-of-the-ring-tuning.md` ("What the chronicle shows, and why") and ticket 29:

6. **Names that begin with "The" have a capital in the middle of a sentence**, as in "Word comes from Aragorn of The Witch-king's riders", and places lack their article, as in "making for Fords of Isen". The same templates put a name first in a sentence and after other words, and the engine doesn't capitalise an entry's first letter. I'd propose that it does, a generic rule, so that the War's data can write "the Witch-king" and "the Fords of Isen". The slices' and the Ember War's entries should already begin with a capital, so their golden runs shouldn't move, and the War's is pinned again.
7. **The Ring passing among the hobbits for months.** Whoever claims it at will 0 turns to the Shadow, his companions take it from him, and he or another takes it back and claims it in turn. Only `frodo-turned` sends a claimer to Barad-dûr, so such a run stays undecided for years: in 4 runs of 2,000 the Ring passes three times or more, in seed 300 eight times in 78 days. I'd propose an anchor in "The Ring taken" that sends any other claimer to Barad-dûr, as `frodo-turned` sends Frodo, reviewed as the arc's other anchors were.
8. **A Black Rider who takes the Ring after the Nine have turned home stays at Minas Morgul** (seed 364), since `the-nine-go-home` gives no goal to reach Barad-dûr. I'd propose that it gives the Nine the goal to reach `barad-dur` at 0.1 that every hunt has, so whichever of them takes the Ring rides home with it. That changes a reviewed effect, so `anchors.md` changes with it.
9. **A company keeps its name when the one it's named for leaves**, as in "Frodo set upon Frodo and his companions" once Frodo has turned. A company's name is fixed in the data, and no rule renames it. I'd propose that a company may name, in the data, the character it's named for, and once they leave it takes the name of its first member who acts, as a company of one has its member's.
10. **The Witch-king "turns against old friends" when his will runs out with the Ring.** Design §5 has a character corrupted to the side they're already on stay on it, but the `corrupted` line says they turn. I'd propose a line of its own for that, from a template a scenario may give, and none without it, since no one changes side. The `claim` line already says what happened.

From the tuning:

11. **A hinge at 95% and an anchor that follows at 75% on the Road** (above, "Tuning and the checks"). Recorded in ticket 29, `anchors.md`, and design §3 and §16. I'd propose keeping the tuned values, since they're what meets the Road's reach on both seed ranges, and letting design §3's "about 50–85%" be where a hinge starts before its arc is tuned.
