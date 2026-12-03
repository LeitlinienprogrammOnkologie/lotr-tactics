# Canon is a set of conditional, probabilistic anchors

The game replays the War of the Ring, but the book's events are anchors: each one rolls only when its preconditions arise in the run, then fires with a probability. Goal weights in the scenario data lean towards canon so those preconditions come up often, and Fate can push any anchor either way. A pure re-enactment would make every run the same cutscene. A pure emergent simulation would lose almost every run to Sauron, because the canonical victory is a long shot by design.

## Considered Options

- **Scripted re-enactment**: canon always happens, and the simulation only fills the gaps. Rejected because it leaves no variety and nothing for Fate to do.
- **Pure emergent simulation from the canonical start**: rejected because runs drift away from anything recognisable within days.
- **Forced anchors**: they fire whatever the state of the run. Rejected because the book's events should happen only when the run leads there. If the Fellowship goes through the Gap of Rohan, Gandalf doesn't fall in Moria.

## Consequences

Most of the design effort goes into tuning base probabilities and goal weights, which needs fast batch runs. That's one reason for [ADR-0004](0004-deterministic-headless-core.md).

## Amendment (December 2026): anchors can be written for roles

An invented world has no canon to take anchors from, and in a run that has diverged far from canon, anchors that name characters stop arising. So an anchor can also be written for a **role**, such as "a ruler who dies with no heir" or "the holder of an item who meets its maker", and fits whoever fills it in that run. Authors still write every anchor. The engine inventing its own events is the pure emergent simulation this ADR rejected, and stays rejected.

Anchors that name characters stay, and the War of the Ring is built from them. How a role is written is decided with milestone 6's rule primitive. Each anchor records its source in the scenario's own words, such as "Appendix B" or "a legend of the Crown", so nothing in the engine or the viewer assumes there is a book.

Fate no longer pushes any anchor, only hinges ([ADR-0010](0010-fate-works-on-the-odds-of-hinges.md)).
