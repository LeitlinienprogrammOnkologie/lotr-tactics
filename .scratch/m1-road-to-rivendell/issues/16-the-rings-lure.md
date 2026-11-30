# 16: The Ring's lure

**What to build:** The lure effect (design §5). Characters near the item feel a pull to take it, scaled by the item's power against their will, and it enters their utility AI as a goal to acquire the item. In this milestone the lure should rarely win, but it's the mechanism that later makes Boromir's breaking and Gollum's pursuit emerge.

**Blocked by:** 14

**Status:** done

- [x] The lure's strength and range are item data.
- [x] Characters nearby get an "acquire the item" goal weighted by the item's power against their will.
- [x] An attempt to take the item from a companion is a contest, and the chronicle records it.
- [x] A test with a strong lure and a companion with low will shows an attempt. With the scenario's default values, none happens in a typical run.

## Comments

**Done (agent):**

- Data: item effect `{ "kind": "lure", "strength": > 0, "range": >= 0 }` -> `Lure(Strength, Range)`; range is in travel days. Template `lureAttempt` (`{date} {character} {item} {holder}`), needed once an item lures. Milestone Ring: strength 4, range 1, template written in our own words.
- Pull: `Lure.PullOn(will)` = strength x (100 - will) / 100, so a full will feels nothing and a spent one the whole strength. Each character who acts, other than the holder, whose company stands within range of the holder's company (travel days along routes, from part way along a route too; companions always) gets an `AcquireItemGoal(Item, Weight = pull)`, a new goal kind that only the lure gives. `Run.LureGoalsOf(character)` reads them as things stand. An item whose holder is killed (in no company) lures no one.
- Decision (utility AI): once a day, after encounters and escapes and before the daily item effects, each lured companion of the holder scores two actions. Taking it = their acquire weight x the chance of winning the taking contest; keeping faith = the total weight of their own scenario goals. Taking must score higher (a tie keeps faith). So a character with no goals tries as soon as they feel any pull.
- Contest: prowess against the holder's prowess, stream "lure" at (character, tick, item). Winning takes the item by force (`ItemHolders.Take`, so a claim doesn't stop it); the existing `itemTaken` entry follows the attempt entry. Losing leaves it with the holder. Nobody leaves the company either way. Both entries are known to the factions of the company's acting members. `Run.LureAttempts` lists `LureAttempt(Tick, Item, Character, Holder, Took)`.
- Seams under test: `ScenarioFile.Load` (`LureFileTests`), `Run.LureGoalsOf` (`LureGoalTests`), `Run.Step` with `LureAttempts`/`HolderOf`/chronicle (`LureAttemptTests`), and the milestone scenario (`OneRingTests`: no attempt over 300 seeds; a copy with Sam's will at 40 tries on day one). Golden runs are unchanged: every will but the holder's is 100, so no one feels a pull.
- Open: characters in range who don't travel with the holder get the goal, but nothing acts on it yet; pursuit (Gollum) needs a way to know where the item is, which ADR-0002 says must come through beliefs. Ticket 18's goal rewriting should also feed the keeping-faith total, which reads the scenario's goals today.
