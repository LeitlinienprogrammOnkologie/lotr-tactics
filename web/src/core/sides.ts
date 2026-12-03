// The sides of a run as the snapshot gives them (ADR-0009): the scenario's sides in the order it declares them, and the
// pairs of sides hostile to each other now. The viewer assumes no side of its own: everything that asks who fights
// whom asks hostility, and everything that orders sides takes the declaration order.
import type { RunSnapshot, Side, SideSnapshot } from './types.ts';

/** On no side: what a faction is when it has joined none, and what the core writes for it. */
export const NEUTRAL = 'neutral';

type Sides = Pick<RunSnapshot, 'sides' | 'hostility'>;

/** Whether `a` and `b` are hostile to each other now. Neutral is hostile to no one, and no side to itself. */
export const areHostile = (run: Pick<RunSnapshot, 'hostility'>, a: Side, b: Side): boolean =>
  a !== b && run.hostility.some(([x, y]) => (x === a && y === b) || (x === b && y === a));

/** Whether the run has exactly two sides, hostile to each other now: then a disposition can be one number. */
export const twoHostileSides = (run: Sides): boolean => run.sides.length === 2 && areHostile(run, run.sides[0].id, run.sides[1].id);

/** The side with the id `side`, or undefined for neutral or an id the run doesn't declare. */
export const sideOf = (run: Pick<RunSnapshot, 'sides'>, side: Side): SideSnapshot | undefined => run.sides.find((s) => s.id === side);

/** A side as the chronicle names it, "the Crown side" or "good side", or "neutral" for no side. */
export const sideText = (run: Pick<RunSnapshot, 'sides'>, side: Side): string =>
  side === NEUTRAL ? NEUTRAL : `${sideOf(run, side)?.name ?? side} side`;
