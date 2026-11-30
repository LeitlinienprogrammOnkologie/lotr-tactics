# Canon is a set of conditional, probabilistic anchors

The game replays the War of the Ring, but the book's events are anchors: each one rolls only when its preconditions arise in the run, then fires with a probability. Goal weights in the scenario data lean towards canon so those preconditions come up often, and Fate can push any anchor either way. A pure re-enactment would make every run the same cutscene. A pure emergent simulation would lose almost every run to Sauron, because the canonical victory is a long shot by design.

## Considered Options

- **Scripted re-enactment**: canon always happens, and the simulation only fills the gaps. Rejected because it leaves no variety and nothing for Fate to do.
- **Pure emergent simulation from the canonical start**: rejected because runs drift away from anything recognisable within days.
- **Forced anchors**: they fire whatever the state of the run. Rejected because the book's events should happen only when the run leads there. If the Fellowship goes through the Gap of Rohan, Gandalf doesn't fall in Moria.

## Consequences

Most of the design effort goes into tuning base probabilities and goal weights, which needs fast batch runs. That's one reason for [ADR-0004](0004-deterministic-headless-core.md).
