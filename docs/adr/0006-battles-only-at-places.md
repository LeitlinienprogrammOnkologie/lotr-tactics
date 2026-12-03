# Battles are fought only at places, and armies pass each other on routes

Hostile armies fight only when they stand at the same place at the end of the day's movement, one round a day until no two hostile sides have armies left there (with two sides, until one has none; [ADR-0009](0009-sides-are-scenario-data.md)). Armies on a route never fight, even when they meet on it going opposite ways. Places are where the war's stakes are (owners, fortifications, garrisons, captures), and Helm's Deep, Isengard and the Fords of Isen are all places, so a battle needs nothing a route would have to add. Settling battles at places keeps a round a plain function of the armies at one place, which the later rules (fortifications, retreats, captures) all build on.

## Considered Options

- **Battles on routes as well**: armies meeting on a route would fight where they meet. Rejected for now because it needs a position along the route, a rule for who reaches the meeting point first, and a way to retreat from the middle of a route, for battles the slices don't need.
- **Armies blocking routes**: an army on a route stops hostile armies from passing. Rejected with route battles; it may come back with supply (design §17).

## Consequences

Two hostile armies marching towards each other along one route swap places without a fight and may then fight at either end. A scenario that wants a battle at a crossing must make the crossing a place, as the Fords of Isen are. Battle code reads armies only at places (`AtPlace`), and the battle-begins entry can always name a place.
