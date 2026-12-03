// Where the map marks a battle: a place where armies of two sides hostile to each other stand now, as the core fights
// one (design §6). Neutral armies fight no one, and allies standing together don't fight each other.
import { areHostile, NEUTRAL } from '../core/sides.ts';
import type { RunSnapshot } from '../core/types.ts';

/** The places where armies of two hostile sides stand: a battle is fought there. */
export function battlePlaces(snapshot: RunSnapshot): Set<string> {
  const sides = new Map(snapshot.factions.map((f) => [f.id, f.side]));
  const at = new Map<string, Set<string>>();
  for (const army of snapshot.armies) {
    if (army.position.kind === 'atPlace') {
      const here = at.get(army.position.place) ?? new Set<string>();
      here.add(sides.get(army.faction) ?? NEUTRAL);
      at.set(army.position.place, here);
    }
  }

  const fought = (here: Set<string>) => [...here].some((a) => [...here].some((b) => areHostile(snapshot, a, b)));
  return new Set([...at].filter(([, here]) => fought(here)).map(([place]) => place));
}
