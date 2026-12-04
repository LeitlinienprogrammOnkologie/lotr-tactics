// Fate's anchors of a whole war as her panel shows them (design §3, §11), as pure functions. Every anchor is listed from the
// first day, by arc, near ones first. Those that follow from another are folded under it, and a hinge never is, since Fate acts
// on it. The slices price any anchor by percentage points, and their panel is a plain list of them (FatePanel.tsx).
import type { AnchorSnapshot } from '../core/types.ts';

/** An anchor folded under another, and how many steps it follows from that one. */
export interface Follower {
  anchor: AnchorSnapshot;
  depth: number;
}

/** An anchor that stands in its arc by itself, and those folded under it, each after the one it follows. */
export interface Family {
  anchor: AnchorSnapshot;
  followers: Follower[];
}

/** An arc's anchors, or with a null arc those that belong to none. */
export interface AnchorGroup {
  arc: string | null;
  families: Family[];
}

/** The anchors about to roll, by id, and in how many days each does (1 is the day ahead), from the worker's lookahead. */
export type Soon = ReadonlyMap<string, number>;

/** The anchors by arc, as the panel lists them: near ones first, and otherwise in the order the scenario brings them. */
export function groupsOf(anchors: readonly AnchorSnapshot[], soon: Soon): AnchorGroup[] {
  const arcs = [...new Set(anchors.map(arcOf))];
  return nearFirst(
    arcs.map((arc) => ({ arc, families: nearFirst(familiesOf(anchors.filter((a) => arcOf(a) === arc)), (f) => nearnessOf(f, soon)) })),
    (group) => nearnessOf(group.families[0], soon),
  );
}

const arcOf = (anchor: AnchorSnapshot) => anchor.arc ?? null;

/** Whether `anchor` has yet to roll and still can, as far as the core can tell. */
export const isToCome = (anchor: AnchorSnapshot) => anchor.rolledOn === null && anchor.passed !== true;

/** The anchors of one arc, with those that follow from another of them folded under it, unless they are hinges. */
function familiesOf(arc: readonly AnchorSnapshot[]): Family[] {
  const foldsUnder = (anchor: AnchorSnapshot) => (anchor.hinge ? undefined : arc.find((a) => a.id === anchor.follows));
  const followersOf = (anchor: AnchorSnapshot, depth: number): Follower[] =>
    arc.filter((a) => foldsUnder(a) === anchor).flatMap((a) => [{ anchor: a, depth }, ...followersOf(a, depth + 1)]);
  return arc.filter((a) => foldsUnder(a) === undefined).map((anchor) => ({ anchor, followers: followersOf(anchor, 1) }));
}

/**
 * How near something is, the nearest first: 0 and the days until it rolls, if that is known; 1 if it can roll any day, once
 * what it waits for comes about; 2 and the day its dates let it; 3 if it has rolled or never will.
 */
type Nearness = readonly [stage: 0 | 1 | 2 | 3, days: number];

const compare = (a: Nearness, b: Nearness) => a[0] - b[0] || a[1] - b[1];

/** A family is as near as its head, or any of its followers that is about to roll, and once the head is done, as they are. */
function nearnessOf({ anchor, followers }: Family, soon: Soon): Nearness {
  const one = (a: AnchorSnapshot): Nearness => {
    const inDays = soon.get(a.id);
    return !isToCome(a) ? [3, 0] : inDays !== undefined ? [0, inDays] : a.opens !== undefined ? [2, a.opens] : [1, 0];
  };
  const counting = followers.map((f) => f.anchor).filter((a) => !isToCome(anchor) || soon.has(a.id));
  return [anchor, ...counting].map(one).sort(compare)[0];
}

const nearFirst = <T>(all: readonly T[], nearness: (one: T) => Nearness): T[] =>
  all
    .map((one) => ({ one, near: nearness(one) }))
    .sort((a, b) => compare(a.near, b.near))
    .map(({ one }) => one);
