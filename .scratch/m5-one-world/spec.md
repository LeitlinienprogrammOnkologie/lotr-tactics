# Milestone 5: One world

**Status:** ready-for-agent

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
- **Milestone 4's leftovers** that belong here: `FactionSnapshot.disposition` can go, the One Ring gets a corruption power if a second item that corrupts joins it, and the snapshot could carry a character's side, so that a corrupted character in no faction doesn't read as neutral in the viewer.
