# The engine knows nothing about Middle-earth: the Ring, anchors and goals are all data

The core knows only generic concepts: places, factions, characters, companies, armies, items with effect types (drain, worn, lure, restricted destruction, claim, bound, returned to maker), goals from a fixed vocabulary, and anchors with a fixed set of effects. Frodo, the One Ring, Gollum at the Cracks of Doom and the Council of Elrond exist only in scenario and map JSON. That allows scenarios with other starting points, keeps canon editable without touching code, and makes the Ring's behaviour come from general rules rather than special cases.

## Considered Options

- **Special-casing the One Ring and key characters in code**: rejected because every canonical quirk would harden into code, and alternative scenarios would mean forking the engine.

## Consequences

Some canonical moments have to be expressed as anchors, for example Gollum at the Cracks of Doom. When something can't be expressed, the fix is to extend the generic vocabulary, never to hardcode a character.

## Amendment (December 2026): no setting at all, not only no Middle-earth

The engine's aim widens from "knows nothing about Middle-earth" to "knows nothing about any setting" ([ADR-0007](0007-whole-world-scenarios-for-any-setting.md)). The test for a new mechanic is whether its name and rules would make sense in another setting's war. Concretely:

- **Sides are data** ([ADR-0008](0008-sides-are-scenario-data.md)). Good and evil were the last moral axis built into the engine.
- **Verdicts are data**: "when this item is destroyed, this side wins", not code about the One Ring ([ADR-0003](0003-run-until-one-side-falls.md), amended).
- **Anchors, random events, item effects and verdicts converge on one primitive**, a rule: a trigger, conditions, a probability and effects. They differ only in how they roll (once, again and again, with a cooldown), whether Fate may act on them, and where they come from. Behaviours that need real logic, such as the lure's pull scaled by an item's power against a character's will, stay generic mechanics in code that rules switch on.
- **An invented test world** in the tests fails the build if an assumption from Middle-earth creeps back in.

The rule stands as before: when something can't be expressed, the fix is to extend the generic vocabulary, never to hardcode a character, a place or a setting.
