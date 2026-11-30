# Characters and factions decide with utility AI acting on their faction's beliefs

Every decision-maker scores its possible actions against weighted goals, using what its faction believes, not the true state of the run. The plot depends on information gaps: Sauron learns where the Ring is only in flashes, and he assumes his enemies want to wield it. An omniscient AI sends the Nazgûl straight to Bag End and ends the war in a week. Utility AI keeps decisions fast and deterministic, which the batch tuning in [ADR-0001](0001-canon-as-conditional-anchors.md) requires.

## Considered Options

- **LLM-driven characters on the local Ollama setup**: rejected for deciding, because they're too slow and non-deterministic for thousands of batch runs. An LLM can still narrate a finished chronicle later.
- **GOAP planner**: rejected as harder to tune than scoring, with no gain at a strategic scale.
- **Omniscient AI**: rejected because it breaks the story's central mechanism.

## Consequences

Hope also responds to beliefs, so false beliefs (a palantír showing carefully chosen truths, a Ring-bearer thought dead) are a real weapon. Every system that reveals information has to go through beliefs, not peek at the true state.
