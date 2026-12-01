# 03: A run's state as plain data

**What to build:** A viewer can read what a run looks like now, and the chronicle entries since it last looked, as plain records that serialise to JSON ([ADR-0004](../../../docs/adr/0004-deterministic-headless-core.md)). The records hold what design §11 says the viewer shows: tokens on the map, the chronicle, the anchor panel and the time controls' tick and date. They use ids for places and routes; the viewer reads map positions from `data/gis/positions/` itself.

**Blocked by:** 02

**Status:** ready-for-agent

- [ ] A snapshot of a run holds its tick, date and ending (or none yet); each company, with its members and where it stands (at a place, or on a route and how far along); each army, with its faction, strength, morale, leader and where it stands; each place's owner; and each character's state and pools.
- [ ] The snapshot holds the anchor panel: for each anchor, whether it has rolled and fired, the probability it would roll at now with Fate's placements, and the placements on it. It also holds Fate's account: budget, free, spent, refunded, locked.
- [ ] The viewer can ask for the chronicle entries after a given one, either the true chronicle or one faction's view (only the entries that faction knows about), as the CLI's `--faction` does.
- [ ] Snapshots and entries serialise to JSON and back through a source-generated context (see 02), with nothing lost. A golden JSON file pins the snapshot of one slice scenario on one seed and tick.
- [ ] Taking a snapshot doesn't change the run: a run snapshotted every tick gives the same chronicle as one never snapshotted.
- [ ] The records are plain data: no references to `Run` or its internals, and no behaviour beyond what a record has.
