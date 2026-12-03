# A run plays out until one side has fallen, and the Ring only decides the war's course

A run doesn't end when the Ring is destroyed or reclaimed. Those are turning points. The run ends when one side has no active characters and a 90-day last stand passes without it reviving, or when the stall rule fires after 365 days without any character changing state. This gives many more distinct outcomes: a mop-up of Saruman after the Ring falls, neutrals rising against a victorious Shadow, a slow collapse into despair after Sauron regains the Ring.

## Considered Options

- **End on the Ring's fate, plus a date cap**: rejected because it cuts runs short and makes neutrals and the remaining characters irrelevant.
- **Neutrals must also be settled before a run ends**: rejected because characters who never pick a side, like Bombadil, would stall every run.

## Consequences

Neutrals stay in play and can be swayed by either side, even during a last stand. Only named characters on a side count; armies never do. Scenarios can add end conditions (slices need them) but can't replace the ending rule.

## Amendment (December 2026): verdicts, the aftermath, and many sides

The war's decision is now a **verdict**, recorded in the chronicle as a turning point, and the run plays on into the aftermath until the ending rule ends it. A verdict is generic scenario data, not engine logic about the Ring: a condition, from the same vocabulary as anchors' preconditions, and the side it decides for. *The War of the Ring* has two: the Ring destroyed (the Free Peoples' side wins) and the Ring held by its maker again (Sauron's side wins). The ending rule records a verdict of its own when one side is left standing before any verdict condition held. A run records one verdict, the first, and never changes it.

- The viewer plays on past the verdict for as long as the person wants to watch, so an ending no longer stops a run that can still be stepped. It is played on only on request, with no ending checked again and Fate closed ([ADR-0004](0004-deterministic-headless-core.md), amended).
- Batch runs stop at the verdict, since playing on can't change it, unless asked to play the aftermath out.
- The ending rule counts any number of sides ([ADR-0009](0009-sides-are-scenario-data.md)): any side left with no active characters gets its last stand, the last side still standing wins, and if every side falls it's a draw. With two sides this is the rule above, unchanged.
- Scenarios no longer end on a date. End conditions that cut a run short were for slices, which are now test fixtures ([ADR-0008](0008-whole-world-scenarios-for-any-setting.md)); the fixtures keep theirs.
