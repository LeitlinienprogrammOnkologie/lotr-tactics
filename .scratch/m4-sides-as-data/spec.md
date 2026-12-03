# Milestone 4: Sides as data

**Status:** done

## Problem Statement

The engine knows two sides, good and evil, as a fixed enum. A faction's disposition is one number from evil to good. Corruption sends a character to "the other side", the ending rule counts good against evil, and battles keep good losses and evil losses. That's a moral axis built into an engine meant to know no setting ([ADR-0005](../../docs/adr/0005-engine-knows-no-middle-earth.md)). It's also too narrow for the wars the engine is now meant to run ([ADR-0008](../../docs/adr/0008-whole-world-scenarios-for-any-setting.md)). Isengard and Mordor are both "evil" and still rivals. The Wheel of Time's wars are mostly fought among the Light's own factions. And a neutral character whose will runs out today is corrupted to "neutral", which means nothing.

The next milestone, One world, will write hundreds of factions, characters, armies and anchors for the War of the Ring. Every one written against good and evil would have to be rewritten later. Sides have to become data first.

## Solution

Make sides scenario data ([ADR-0009](../../docs/adr/0009-sides-are-scenario-data.md)), as a refactor whose proof is exact.

When this milestone is done:

- A scenario declares its sides, any number of them, and which are hostile to which. An anchor can make two sides hostile or end their hostility during a run.
- Each faction, and each character outside a faction, holds a disposition toward each side. A move toward a side is a move away from every side hostile to it. With two sides hostile to each other, this is exactly today's single disposition.
- Everything that read "the other side" reads hostility instead:
  - armies sighting, fighting, capturing and retreating
  - battle risk and overruns
  - encounters
  - captives walking free
  - companions parting
  - army leaders
  - wearing and signals
  - envoys and their rivals
  - harm to the places a faction cares about
- Corruption goes to the side named by what corrupted the character.
- The ending rule counts any number of sides: the last side standing wins, and if every side falls it's a draw.
- The three slices (the road to Rivendell, Helm's Deep, Rohan and the Ents) move out of `data/` into the tests as frozen fixtures. Their golden runs and tuned shares don't move.
- A small invented test world with three sides proves the engine generic and fails the build if a setting's assumption creeps back in.
- The viewer's faction panel shows each faction's leaning across many sides.

## User Stories

### Fate, the player

1. As Fate, I want the slices to play exactly as before in the CLI and the viewer, so that nothing I've watched changes under me.
2. As Fate, watching in the viewer, I want the faction panel to show where each faction leans among all the sides, so that I can follow a war with more than two.
3. As Fate, I want the chronicle to tell me when two sides become hostile or make peace, so that a falling-out between allies reads as a turning point.

### Scenario author

4. As a scenario author, I want to declare a scenario's sides, with an id and a name, and which pairs are hostile, so that a war can have the sides its story has.
5. As a scenario author, I want to give a faction a disposition toward each side, or one number when there are exactly two sides hostile to each other, so that simple scenarios stay simple.
6. As a scenario author, I want an anchor effect that makes two sides hostile or ends their hostility, and a precondition on whether two sides are hostile, so that allies can fall out and enemies make peace.
7. As a scenario author, I want an anchor's disposition shift to name the side it moves a faction toward or away from, so that a shift means the same thing with any number of sides.
8. As a scenario author, I want an item that corrupts to name the side it corrupts to, and an anchor that corrupts a character to name the side too, so that corruption never depends on there being one "other side".
9. As a scenario author, I want the chronicle templates that belong to a side (joining it, winning) to be declared with that side, in my own words, so that the engine holds no side's wording.
10. As a scenario author, I want clear load errors that name the bad field: an unknown side, a side hostile to itself, a hostility pair named twice, a single-number disposition in a scenario without exactly two hostile sides, and a corruption with no side to go to.

### Tuner

11. As a tuner, I want the batch report's sides tally to have one column per declared side plus neutral, so that a three-sided war's results read straight off it.
12. As a tuner, I want the slices' target shares and speed checks to pass unchanged, so that the refactor costs nothing I've tuned.

### Developer and maintainer

13. As a developer, I want the slices to live in the tests, self-contained (scenario, map, import recipe and a copy of the calendar), so that changes to `data/` for the War of the Ring can never move them.
14. As a developer, I want every slice's golden run, the browser's golden-run check, and the slices' target shares and speed checks to stay exactly as they are, so that any difference shows a bug in the refactor.
15. As a developer, I want an invented test world with three sides, whose hostility changes during a run, with a golden run of its own, so that the engine is proved generic without a second setting.
16. As a developer, I want a build test that the core's source names no side, no "good" and no "evil", so that the fixed axis can't come back.
17. As a developer, I want every new draw to go through the keyed random source with stable keys, and every loop over sides to run in declaration order, so that runs stay deterministic (ADR-0004).

## Implementation Decisions

The milestone's shape was settled in a grilling session on 2 December 2026 (see the design's header, ADR-0008 and ADR-0009): sides as data with changing hostility, one disposition per side coupled through hostility, corruption to a named side, the ending rule over many sides, the slices as frozen fixtures whose golden runs mustn't move, the invented test world, and this milestone coming before One world. The data shapes, wordings and smaller rules below were proposed by this spec and accepted by the user in a review on the same day: the fixtures and no default sides, the data shapes, the side templates and ids, the joining rule with many sides, the strike split and captures among allies, corruption by the first item in scenario order, the CLI reports, the viewer's palette and bars, and the build guards.

### The slices become fixtures

- Each slice moves to `tests/LotrTactics.Tests/Fixtures/<slice>/`, holding:
  - its scenario
  - its map and import recipe
  - a copy of the Shire Reckoning calendar
- References inside the files point within the folder. The calendar is copied, not referenced from `data/calendars/`, so a fixture is frozen whole.
- Everything that finds them moves with them:
  - the tests' path helpers
  - `golden-runs.json`
  - the viewer's scenario list and copy script
  - the map import's tests
  - the milestone docs' paths
- The map import still writes positions to `data/gis/positions/`, where the viewer reads them.
- `data/scenarios/` and the slice maps leave `data/`. `data/calendars/` stays, for the War of the Ring.
- The viewer keeps playing the slices until One world brings the War of the Ring.

### Sides and hostility

- A scenario declares `sides`, each with an `id` and a `name`, and `hostility`, a list of pairs of side ids. Hostility is symmetric. A side hostile to itself, an unknown id, or a pair named twice is a load error.
- There's no default: every scenario declares its sides, the fixtures and the tests' scenario helpers included. The fixtures declare `good` and `evil`, named so that every printed word stays the same.
- The run keeps the hostility between sides, starting from the scenario's.
- A new anchor effect makes two sides hostile or ends their hostility (`{ "kind": "setHostility", "sides": [a, b], "hostile": true | false }`). It applies at once when its anchor fires, like a disposition shift.
- A new precondition holds when two sides are, or aren't, hostile.
- A change of hostility is a chronicle entry known to every faction, from new templates (`becomeHostile` and `makePeace`, with `{date}` and slots for the two sides' names). The templates are needed only when the scenario can change hostility.
- Hostility is open to see, as sides are (ADR-0002's amendment on sides).
- Every side string in data becomes a side id: the `onSide` precondition, `ownedBy` and `heldBy` end conditions, and so on. Neutral stays the word `neutral` and can't be a side's id.

### Dispositions toward each side

- A faction, or a character outside a faction, holds a disposition toward each declared side, each from −100 to +100.
- In data, `dispositions` maps side ids to numbers, and missing sides are 0. A single `disposition` number is allowed only when the scenario has exactly two sides, hostile to each other: it's the disposition toward the first declared side, and its negative toward the second.
- **Joining**: a faction on no side joins the side it favours most among those at +60 or more. A faction on a side moves to another only when its disposition toward that one reaches +60 and is higher than toward its own. It falls back to neutral when its disposition toward its own side comes inside +30. Ties go to the side declared first.
- **Moving**: a move of n toward a side raises the disposition toward it by n and lowers it by n toward every side hostile to it. A move away does the reverse. Each disposition is clamped to −100…+100.
- With two sides hostile to each other, this is exactly today's single disposition. The tests check that on random sequences of moves.
- Everything that moves a disposition names a side:
  - **Harm**: moves away from the harming side.
  - **Envoy**: a won persuasion contest moves toward the envoy's side.
  - **Pull**: moves toward the side the leader pulls to.
  - **Anchor shift**: `{ "kind": "shiftDisposition", "faction", "toward" | "awayFrom": side, "by": n }`. The fixtures' signed `by` becomes `toward` the first side, or `awayFrom` it for a negative `by`.
- **Side templates**: joining a side is that side's template (`sides[].templates.joins`). Falling back to neutral stays one scenario template, `fallsBackToNeutral`.
- **Fixed** stays a plain flag: no disposition of a fixed faction moves.

### What reads hostility

Wherever the engine asked "the other side" or "opposed", it asks whether the two sides are hostile now. With two hostile sides, each rule below is today's exactly.

- **Armies**:
  - They sight, fight and fear armies of hostile sides.
  - A battle goes on at a place while two hostile sides have armies there.
  - In a round, each side's strike is split among the hostile sides present in proportion to their effective strength. A side's losses are the sum of what's aimed at it, shared among its armies as now.
  - Battle risk scales a character's danger by the hostile share of the strength there.
  - A retreat goes to an adjacent place with no army of a side hostile to the retreating one, preferring one its side owns.
- **Captures**: a place is captured when no army of its owner's side is there and an army of a side hostile to the owner's is. It passes to the first such army's faction in scenario order. A place no one owns goes to the first army of any side to stand there alone. A neutral-owned place is taken by no one.
- **Battle chronicle**: the losses slots become one per side, `{losses:<side id>}`, so the fixtures' `{goodLosses}` becomes `{losses:good}` and prints the same.
- **Encounters, captives, companions, army leaders, wearing**: a company falls upon a company of a hostile side. Captives walk free when their captors' side is no longer hostile to theirs. Companions part when their sides become hostile. An army leader leads an army of their own side. The eyes a worn item's signal reaches are a hostile side's.
- **Envoys**: a rival is someone acting for a side hostile to the envoy's.
- **Harm**: a side the faction isn't on harms its places. Neutral armies harm no one.
- **When it takes effect**: a change of hostility, like a change of side, takes effect everywhere at once, and one made at the end of a day holds the next day.

### Corruption to a named side

- An item that can corrupt (with a drain or a claim) names the side it corrupts to (`items[].corruptsTo`).
- A character whose will runs out, or who claims an item, is corrupted to that item's side. With several such items, the side of the first in scenario order wins.
- An anchor's change of state to corrupted names the side too.
- It's a load error if a character could be corrupted with nothing naming a side.
- The side is recorded when they're corrupted, as now, and they're in play for it.
- They search for, report to and decide by the first faction on that side, as now.
- The road to Rivendell fixture's Ring names `evil`.

### The ending rule over many sides

- Each side that has ever had an active character can fall. When it has none, a last stand opens for it. Anything that gives it an active character during the last stand revives it.
- A last stand that closes with the side still empty ends it: the side has fallen.
- When only one side that can fall still stands, it wins. When every such side has fallen, it's a draw.
- This milestone keeps today's endings: winning still ends the run. Verdicts and playing on come with One world.
- Each side declares its own winning template (`sides[].templates.wins`). The scenario keeps `draw` and `undecided`.
- Ending ids in batch tallies become `<side id>-wins`, so the fixtures' `good-wins` and `evil-wins` stay the same.
- End conditions on a side take side ids.

### Reports and snapshot

- **Closing faction lines in `run`**: with two hostile sides, unchanged ("disposition 64, good side, led by …"), so the golden runs stay byte-identical. With more sides, the line lists the disposition toward each side in declaration order.
- **The batch's sides tally**: one column per declared side, named by its name, then neutral. The CLI tests' expected text is updated. The counts don't change.
- **The run snapshot** gains:
  - the scenario's sides, with ids and names
  - the hostile pairs as they stand
  - each faction's dispositions toward each side
- The tick-1 snapshot golden is regenerated for the new fields only.

### Viewer

- Sides come from the snapshot.
- **Colours**: sides take colours from a palette in declaration order, the first side getting today's good colour and the second today's evil colour. The slices look exactly as they do now.
- **Faction panel**: shows each faction's side and leader and its leaning across the sides. That's a small bar per side marked at +30 and +60, or for exactly two hostile sides, today's single bar.
- **Map**: a place shows a battle where two hostile sides are present.
- **Turning points**: a change of hostility is one, with a card.
- **Following**: with no person's choice yet, the clock follows the biggest company of the first declared side.

### Invented test world

- A tests-only scenario on a small invented map: three sides, such as two allied realms and a horde hostile to both. An anchor turns the allies hostile to each other partway through.
- It covers:
  - a battle with three sides at one place
  - a capture by an ally's army
  - sway that moves a faction away from one side and toward the sides hostile to it
  - corruption to a named side
  - companions and captives across the change of hostility
  - the last side standing winning
- It has a golden run of its own.
- It grows with each later generic mechanic (ADR-0008). Its names are invented, never from any book.
- A build test checks that the core's source names no side: no identifier or string `Good` or `Evil`. It sits next to `EngineContentTests`.

## Testing Decisions

- **One seam: the run.** Behaviour is tested by loading a scenario from JSON, starting a run with a seed (and fate placements where relevant), simulating, and asserting on what the run exposes, as milestones 1 to 3 did.
- **Exactness is the headline check.** These must all pass with no expected file changed:
  - the six golden runs
  - the browser's golden-run check
  - every slice's per-anchor tests, target shares on both seed ranges, and speed checks

  A test that needs its expectation changed means the refactor changed behaviour, unless the change is purely in a printed format this spec names (the batch's sides tally and the snapshot's new fields).
- **Two-side equivalence**: property tests over many random sequences of moves check that the per-side dispositions of a two-side scenario give exactly the single disposition and side the old rules gave.
- **Synthetic scenarios** keep testing the rules. The scenario helpers (`SwayScenario`, `ArmyScenario`, `EncounterScenario`, `EndingScenario` and the rest) declare sides. A three-side helper covers:
  - the joining and fall-back thresholds with many sides, and ties
  - the coupling of moves through hostility
  - a battle with three sides, and the strike split
  - retreats and captures among allies
  - a change of hostility and everything it does
  - corruption to a named side
  - the ending rule with three sides, including a draw
- **Scenario file tests** check that sides, hostility, per-side dispositions and the new effect and precondition load, and that each kind of bad data fails with an error naming the field.
- **The invented test world** has a golden run, and tests for each behaviour it covers.
- **Build checks**: the determinism bans, `EngineContentTests`, and the new test that the core names no side.
- **Viewer**: `node --test` tests for the palette, the per-side bars and the battle marker.

## Out of Scope

- Verdicts, playing on past them, and the Ring's restricted destruction, bound and returned-to-maker effects (milestone 5).
- The War of the Ring's world: its map, cast, factions and anchors (milestone 5).
- Hidden allegiance, and a new side forming during a run (ADR-0009).
- Growing incidents across the world, and the rule primitive (milestone 6).
- Choosing which company the viewer follows, and pan and zoom (milestone 5).
- Tuning anything. Nothing should need it.

## Further Notes

- **Incidents come first.** The random-events effort (`.scratch/random-events/`, incidents for companies and armies) is merged into master before this milestone starts, and the branch takes master in. So:
  - The road to Rivendell and Helm's Deep fixtures take their incident files with them.
  - Incidents' `side` filter becomes a side id like every other side string, `good` or `evil` in the fixtures.
  - Their golden runs are pinned with incidents on, and are what this milestone must not move.

- **Order of work**:
  1. Move the slices to fixtures first, so every later ticket's exactness checks run against their new home.
  2. Then make sides data while keeping exactly two hostile sides, which is the large mechanical refactor.
  3. Only then open the engine to more sides, in separate tickets for dispositions, hostility in the war, changing hostility, corruption and the ending rule.
- **Where to look**: the code-wide inventory of two-side assumptions is about 54 core files, the CLI's `FactionReport` and about 10 viewer files.
  - `Factions/Side.cs` is the heart.
  - `CharacterStates.cs` computes the switched-to side as `Opposite()`.
  - `Battles.cs` keeps good and evil losses.
  - `EndingRuleCheck.cs` loops over `[Good, Evil]`.
  - `ScenarioFile.*` parses `"good"`/`"evil"` in three places.
  - In the viewer: `web/src/map/theme.ts`, `map/travel.ts` (a hard-coded `opposite()`), `map/MapView.tsx` and `watch/factions.ts`.
- **The WebAssembly project** is `src/LotrTactics.Browser`. The empty `src/LotrTactics.Web.Engine` folder holds only build output and can be deleted.
- The code review at the end should check the spec against ADR-0002 (sides and hostility open to see), ADR-0003 (the ending rule), ADR-0004 (determinism), ADR-0005 (no setting in the engine) and ADR-0009.

## Decided during implementation

Where building the milestone settled something this spec left open, or chose differently from it. Each points to where it's recorded.

- **Corruption power.** Each item that can corrupt has one (`items[].corruptionPower`, 1 unless it gives its own). Of the items a character holds, the one with the greatest names the side they go to, whichever of them broke their will or is claimed, and the first in scenario order if they are equal. This replaces "that item's side" for a claim, and first in scenario order alone (the user, 3 December 2026; ticket 11, design §5).
- **An effect that lowers a will** names the side it corrupts to, and a will that fails with no corrupting item held goes to the side named by the last thing that lowered it (the user, 2 December 2026; ticket 06, design §5).
- **Corrupted to their own side**, a character keeps serving their own faction while it is on that side, not the first faction on it (the user, 3 December 2026; ticket 11, design §5).
- **Allies at a battle** are sides not hostile to a character's that are hostile to the enemy there, so an army at peace with both changes nothing for an overrun or a battle's danger (ticket 04, then the user, 3 December 2026; ticket 11, design §9).
- **An ally of a place's owner** neither takes the place nor keeps it from being taken, and a place no one owns goes to no one while allies hold it together (ticket 04, design §9).
- **A change of hostility parts companions** so that the company keeps those who come first in it. A corrupted member leaves as an active one does (tickets 05 and 11, design §5).
- **A side that has fallen stays fallen** for the rest of the run. The one side left wins only if it has someone in play, and otherwise the run is a draw (ticket 07, design §10).
- **Every side's `wins` and `joins`** are needed where any side's is: working out which sides a scenario can put someone on isn't worth it (tickets 02 and 07). Anything that can corrupt a character counts as able to put one on a side, so a scenario whose characters all start neutral needs those templates too (ticket 11).
- **`either`** can't be a side's id, as `neutral` can't: it's the incident filter's "any side" (ticket 02).
- **`forGood` became `permanent`** in the `changeState` effect, so the core names no side (ticket 09).
- **One number** stands for a faction's two dispositions only where they are each other's negative. A move made while the two sides were at peace can pull them apart, and then `run`'s closing line and the viewer give one for each side, even once the sides are hostile again (ticket 11).
- **`FactionSnapshot.disposition`**, toward the first side, stays though the viewer no longer reads it: taking it out would take lines out of the tick-1 snapshot golden, which this milestone may only add to. It can go in milestone 5 (ticket 11).
- **The viewer's per-side bars** are drawn with flat blocks, not a gradient (ticket 10).
