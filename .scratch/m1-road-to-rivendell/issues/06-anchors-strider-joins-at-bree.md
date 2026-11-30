# 06: Anchors: Strider joins the company at Bree

**What to build:** The anchor engine (design §4, ADR-0001) with its first anchor, end to end. An anchor has preconditions on the run's state, a base probability and effects. It rolls only when its preconditions hold, uses the keyed random source, and fires at most once. The first anchor is Strider waiting at Bree and joining the hobbits' company when they arrive.

**Blocked by:** 03

**Status:** done

- [x] Anchors are scenario data. The engine knows nothing about Strider or Bree.
- [x] Supported preconditions are characters being at a place, a date window, and another anchor having fired or not fired.
- [x] The first effects are moving a character, and joining or leaving a company.
- [x] A firing produces a chronicle entry from the anchor's template. A roll that doesn't fire produces nothing.
- [x] Tests show that the anchor never rolls when its preconditions don't hold (the hobbits never reach Bree), that it fires at the expected rate across seeds when they do, and that the same seed always gives the same outcome.

## Comments

**Done (agent):**

- Data: the scenario's optional `"anchors"` list. Each anchor has `id`, `name`, `probability` (the base probability, 0 to 1), optional `preconditions` and `effects`, and a `template` with the slot `{date}`. Preconditions: `atPlace { characters, place }`, `dateWindow { from?, to? }` (inclusive, at least one end), `fired { anchor }` and `notFired { anchor }`. Effects: `moveCharacter { character, place }`, `joinCompany { character, companyOf }` and `leaveCompany { character }`. The full shape is in `src/LotrTactics.Core/Scenarios/ScenarioFile.Anchors.cs`. Loading rejects unknown kinds, unknown characters, places and anchors, an anchor that names itself, a joiner who joins their own company, a probability outside 0 to 1 and an empty or backwards date window, each with where it is in the file.
- Rolling: an anchor rolls once, on the first tick all its preconditions hold, and never again whether or not it fires (recorded in design §4). Each tick, after the companies move, anchors are considered in scenario order, so one later in the list already sees an earlier one's firing and effects. "At a place" means the same as for the `reaches` end condition: there at the end of the tick, or arrived during it. `notFired` means it hasn't fired so far, so it also holds before the other anchor rolls.
- Randomness: each roll is one `KeyedRandom.Uniform` draw on the stream "anchor rolls", keyed by the anchor's id with tick 0. The draw doesn't depend on when the anchor rolls, so for one seed raising a probability can only turn a miss into a firing. `Run.AnchorRolls` lists every roll as `AnchorRoll(Anchor, Tick, Probability, Fired)`.
- Effects: a character who leaves (or is moved away from others) forms a company of one, named after them and with their id as its id, or `<id>-2` and so on if that id is taken. A company that loses its last member is removed.
- Scenario: Strider waits at Bree as a company of one, and `strider-joins-at-bree` (probability 0.85, for ticket 19 to review) rolls when Frodo and Strider are both there. In the golden run (seed 1) it fires on 27 September.
- Seams under test: `ScenarioFile.Load` (`AnchorDataTests`), `Run` on the test map (`AnchorTests`), and the real scenario with its golden run (`StriderAtBreeTests`, `RoadToRivendellTests`).
