# The engine knows nothing about Middle-earth: the Ring, anchors and goals are all data

The core knows only generic concepts: places, factions, characters, companies, armies, items with effect types (drain, worn, lure, restricted destruction, claim, bound, returned to maker), goals from a fixed vocabulary, and anchors with a fixed set of effects. Frodo, the One Ring, Gollum at the Cracks of Doom and the Council of Elrond exist only in scenario and map JSON. That allows scenarios with other starting points, keeps canon editable without touching code, and makes the Ring's behaviour come from general rules rather than special cases.

## Considered Options

- **Special-casing the One Ring and key characters in code**: rejected because every canonical quirk would harden into code, and alternative scenarios would mean forking the engine.

## Consequences

Some canonical moments have to be expressed as anchors, for example Gollum at the Cracks of Doom. When something can't be expressed, the fix is to extend the generic vocabulary, never to hardcode a character.
