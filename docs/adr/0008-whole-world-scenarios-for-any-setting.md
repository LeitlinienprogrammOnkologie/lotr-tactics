# A scenario is one war across its whole world, and the engine is a generic simulator of such wars

A scenario is one war, simulated across its whole world from one canonical start. *The War of the Ring* starts on 23 September 3018 and plays the whole theatre of the war at once: every faction, character and army exists from the first day and acts on its own goals and beliefs, whether or not anything is happening near it. The same rules run in every region every day. Slices of the war that each had their own map and cast (the road to Rivendell, Helm's Deep, Rohan and the Ents) proved the mechanics, but a game where Fate tips the war needs the war to be one connected run: what happens at the Hornburg should depend on what happened at Weathertop.

The engine aims to be a **generic simulator of world-spanning wars**, proved on The War of the Ring. Other wars of Middle-earth (the War of Wrath, the war of the Elves and Sauron in the Second Age) or other settings entirely are scenarios it could run. It gets there by growing a generic vocabulary, not by expressing arbitrary rules in data: each new mechanic is named for what it does in any setting ("instant travel for those with a capability", never "Travelling"), and everything particular to a setting stays data ([ADR-0005](0005-engine-knows-no-middle-earth.md)). Whether a second setting is ever built is decided once The War of the Ring runs as a whole world.

## Considered Options

- **More slices, one per milestone, joined into a full scenario at the end**: rejected. Each slice duplicates the cast, armies, anchors and settings of its neighbours with drifting values (Théoden's will and hope, Aragorn under two ids, Helm's Deep's anchors copied with other odds), and its tuning answers a question no whole-world run asks.
- **Several starting points into one war** (start at Bag End, or at the Hornburg on 2 March): rejected. Every start is a hand-written snapshot that must agree with the world, which costs more with every region. A later start can come from a saved run instead.
- **Coarser rules for quiet regions** (armies as plain numbers, characters asleep until something touches them): rejected. It's a second simulation with its own bugs and seams where actors cross between the two. If the world is too slow, the one simulation gets faster.
- **A rules language or scripting in data, so any setting's mechanics need no code**: rejected. It's a programming language, and it would cost the deep, test-first modules, the build-time determinism bans and tuning that can be reasoned about.

## Consequences

- **Nothing appears from nowhere.** A force that exists on the start date is in the world from the first day: an unroused force, such as the Ents or the éoreds, is an ordinary army holding its home place, and anchors, and later incidents, rouse it by rewriting its goals. An anchor adds an army only for a force truly raised during the war. A named creature tied to a place, such as the Balrog or Shelob, is a character holding its lair.
- **Each being has one id** in a scenario, with its values as they stand on the start date.
- **The War of the Ring covers the theatre of the war**: Eriador, the Misty Mountains, Rhovanion, Rohan, Gondor and Mordor. Harad, Rhûn and Umbar are edge places that armies arrive from. Places are grouped into **regions**.
- **Scenarios share only what they reference**: calendars, and a library of common incidents. Each scenario has its own map, cast, factions and anchors, so a being who lives through several ages is defined anew in each.
- **The slices become test fixtures.** They move out of `data/` into the tests, frozen with their golden runs and tuned shares, as benches for one mechanic each. They aren't kept in step with the world.
- **An invented test world** guards the engine against setting-specific assumptions: three sides to start with, and a case for each generic mechanic as it arrives.
- **A run plays on past the war's decision** ([ADR-0003](0003-run-until-one-side-falls.md), amended): a verdict is recorded, the aftermath plays out, and batch runs stop at the verdict.
- **Cost is measured, not assumed.** The core counts its work deterministically (paths searched, pairs checked, rules evaluated) and tests pin the counts. A generated world at 1×, 2× and 4× size reports how costs grow. The whole world's speed check is a multiple of a reference batch timed just before it, so it passes or fails alike on a slow and a fast machine.
- **Built only when first needed**: stats a scenario declares beyond the engine's ratings and pools, capabilities and routes only some may use, a map pipeline that doesn't depend on ME-GIS, factions choosing their armies' goals, hidden allegiance, and renaming `LotrTactics`.

## Amendment (December 2026): worlds that evolve, with the Wheel of Time as a check

The goal is now a **generic simulator of epic fantasy worlds that evolve**, proved on the War of the Ring. "Evolve" means two things:

- **Within a war, the world changes for good.** Realms fall, new sides form, heirs and leaders rise, places are ruined. Little of this exists yet: armies come and go, places change hands, and factions change side and leader, but nothing creates a character, faction, place or side during a run. Each such mechanic is built when a scenario needs it, with a generic name and a case in the invented test world.
- **The world a war leaves behind can start the next one**, with new anchors written for it. How is designed when there's a second war to start.

One run flowing through ages of war and peace, with births, ageing and deaths, is recorded as a possible direction, not a promise. It needs a different time scale. A slice of 15 characters and 17 places costs about 0.2 ms a simulated day, so a century would take about 8 seconds a run, and a thousand runs over two hours, before any growth to a whole world. It would also reopen this ADR's rejection of coarser rules for quiet regions.

**The War of the Ring still comes first**, and milestones 5 and 6 keep their order. A second setting is still decided once the War of the Ring runs as a whole world. *The Wheel of Time* is the leading candidate, and until then a design check: every generic mechanic from milestone 5 on has to answer whether it would survive it. Its needs, as far as they can be told now (what it asks of the books is from memory, to be verified before anything is built on it):

| It needs | Here | When |
| --- | --- | --- |
| Wars within one side, and sides that change | Built ([ADR-0009](0009-sides-are-scenario-data.md)) | Milestone 4 |
| A war of two years or more, with hundreds of characters | Cost is measured by size, not yet by length | Milestone 5 measures both |
| Characters in several groups at once, such as a nation and an order | One faction each, and a second is a load error | Milestone 5's data names each character's **main faction**, so other memberships can be added later. The main faction goes on deciding side and beliefs |
| Characters who bend chance around them | Nothing | A **weight of fate**, with which a placement on a hinge that involves the character counts for more, when a scenario needs it. Such characters never bend contests by themselves |
| Instant travel, and powers beyond the ratings and pools | Deferred capabilities and declared stats | From the Moria arc on |
| A true side others don't see | Deferred (ADR-0009) | A milestone of its own |
| Wills worn down by a condition, not an item | Only items drain a will day by day | With the setting |
| Characters who come back from death, and weapons that undo what was done | A killed character is dead for good, and undoing the past doesn't fit a run that only goes forward | With the setting |
| A faction that splits | Nothing | Among the mechanics of an evolving world |
| A map with no GIS source | Deferred | With the setting |

The content rules of design §13 hold for any setting: our own words, no quoted text, and no map art in the public repo.
