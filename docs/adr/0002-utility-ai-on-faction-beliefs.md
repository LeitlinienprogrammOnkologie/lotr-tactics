# Characters and factions decide with utility AI acting on their faction's beliefs

Every decision-maker scores its possible actions against weighted goals, using what its faction believes, not the true state of the run. The plot depends on information gaps: Sauron learns where the Ring is only in flashes, and he assumes his enemies want to wield it. An omniscient AI sends the Nazgûl straight to Bag End and ends the war in a week. Utility AI keeps decisions fast and deterministic, which the batch tuning in [ADR-0001](0001-canon-as-conditional-anchors.md) requires.

## Considered Options

- **LLM-driven characters on the local Ollama setup**: rejected for deciding, because they're too slow and non-deterministic for thousands of batch runs. An LLM can still narrate a finished chronicle later.
- **GOAP planner**: rejected as harder to tune than scoring, with no gain at a strategic scale.
- **Omniscient AI**: rejected because it breaks the story's central mechanism.

## Consequences

Hope also responds to beliefs, so false beliefs (a palantír showing carefully chosen truths, a Ring-bearer thought dead) are a real weapon. Every system that reveals information has to go through beliefs, not peek at the true state.

## Amendment (December 2026): who owns a place is open to see

Milestone 2's armies decide on their faction's beliefs about hostile armies, but they read the true owner of every place, as at the start of the day, not a belief about it. That is a deliberate exception to "every system that reveals information goes through beliefs". The code review of milestone 2 found it, and it is kept for these reasons:

- Owners are open to see, like the map. A place's banner, its gates shut or open, and whose people live there are known across the country, as the map's places and routes are common knowledge.
- Owners change rarely and in plain sight: only by a capture, at the end of a day, when one side's armies stand there and none of the other side's do.
- Telling an army which places its side owns says nothing about where the enemy's armies or characters are, which is the information the plot depends on (Sauron learning where the Ring is only in flashes). An army still weighs hostile armies only through its faction's sightings of them.

The exception reaches allies too. A capture is a chronicle entry known only to the place's old and new owners, so an allied faction of the same side is not told of it, yet its armies read the new owner like everyone else's. That is accepted on the same grounds: the chronicle records who learns of the event as news, while an owner, once changed, is there for anyone to see.

If a later scenario needs owners to be secret or rumoured, owners should become beliefs, learned through sightings and the capture entry, and this amendment should be withdrawn.

### Sides are open to see too (December 2026)

Milestone 3 lets a faction's disposition move during a run, and its side with it. Armies deciding where to march, and everything else that depends on side, read the side each faction is on now, as armies read owners, not a belief about it. That is kept on the same grounds:

- Sides are open to see. A people taking up arms for one side, or laying them down, happens in plain sight and is talked of across the country, as a place's banner is.
- A side changes rarely, and only when a disposition crosses a threshold. A change of side is a chronicle entry known to every faction.
- Knowing which side a faction is on says nothing about where its armies or characters are. An army still weighs hostile armies only through its faction's sightings of them, and a faction that changes side keeps the beliefs it had.

If a later scenario needs a faction's change of side to be secret, as a betrayal kept hidden until the battle, sides should become beliefs learned through the chronicle entry, and this part of the amendment should be withdrawn.

Milestone 4 makes sides scenario data, any number of them, with hostility between them that an anchor can make or end during a run ([ADR-0009](0009-sides-are-scenario-data.md)). Hostility is open to see on the same grounds as sides: armies fear, sight and fight, companions part, and captives walk free by the hostility between sides as it stands now, not a belief about it. Two peoples falling out, or making peace, happens in plain sight, so a change of hostility is a chronicle entry known to every faction, and it says nothing about where anyone's armies or characters are. If a later scenario needs an alliance or a truce to be secret, hostility should become a belief with sides, and this paragraph should be withdrawn with them.

## Amendment (December 2026): where a faction's leader is, is open to its envoys

Milestone 3's envoys make for wherever the leader of the faction they would sway is, as it stands at the start of the day, not where their own faction believes the leader is: the place the leader stands at, or, for a leader on a route, the place they're making for. So a leader on the move reveals to the envoys where they're going. That is a second deliberate exception, kept for these reasons:

- A faction's leader holds court in plain sight. Where a king sits, and where he rides to, is known across the country, so an envoy setting out to argue with him knows where to go, as Gandalf knows to ride for Edoras.
- It tells the envoy nothing about where the enemy's armies or characters are, only where one named character of the faction being swayed is. An envoy who meets a rival there learns of them as anyone does, through detection.
- Without it, an envoy whose faction had never sighted the leader would search the whole map, and the swaying the design counts on would hang on chance sightings.

If a later scenario needs a leader in hiding, such as one travelling in secret, where that leader is should become a belief, and this amendment should be narrowed to leaders who don't hide.
