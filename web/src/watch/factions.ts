// A faction as the faction panel shows it (design §5): its disposition on a bar from -100, the evil end on the left, to
// +100, the good end on the right, marked where a faction joins a side (±60) and where one on a side falls back to
// neutral (inside ±30); its side; and its leader, with the state they are in when that is not active, since a leader's
// state decides where they pull their faction.
import type { FactionSnapshot, RunSnapshot, Side } from '../core/types.ts';
import { stateText } from './states.ts';

// These mirror the core's thresholds in src/LotrTactics.Core/Factions/Side.cs, which the snapshot doesn't carry:
// Dispositions.Highest, Dispositions.JoinsSideAt and Dispositions.FallsBackInside. Change them together.

/** How far a disposition goes either way, as `Dispositions.Highest`. */
export const DISPOSITION_LIMIT = 100;

/** A faction joins a side when its disposition reaches this, either way, as `Dispositions.JoinsSideAt`. */
export const JOINS_SIDE_AT = 60;

/**
 * A faction on a side falls back to neutral when its disposition comes inside this, either way, as
 * `Dispositions.FallsBackInside`.
 */
export const FALLS_BACK_INSIDE = 30;

/** Where `disposition` sits along the bar: 0 at -100, the evil end, 0.5 at 0, and 1 at +100, the good end. */
export function barPosition(disposition: number): number {
  const kept = Math.min(Math.max(disposition, -DISPOSITION_LIMIT), DISPOSITION_LIMIT);
  return (kept + DISPOSITION_LIMIT) / (2 * DISPOSITION_LIMIT);
}

/** The marks on the bar, left to right, each where it sits and whether a faction joins a side there. */
export const marks = [-JOINS_SIDE_AT, -FALLS_BACK_INSIDE, FALLS_BACK_INSIDE, JOINS_SIDE_AT].map((disposition) => ({
  disposition,
  at: barPosition(disposition),
  joins: Math.abs(disposition) === JOINS_SIDE_AT,
}));

/**
 * The threshold zone a disposition is in. At ±60 or beyond, a faction joins that side or stays on it. In the gap, from
 * ±30 up to ±60, a faction on that side stays on it and a neutral one stays neutral. Inside ±30, a faction on either side
 * falls back to neutral.
 */
export type Zone = 'evil' | 'evilGap' | 'neutral' | 'goodGap' | 'good';

export function zoneOf(disposition: number): Zone {
  if (disposition >= JOINS_SIDE_AT) {
    return 'good';
  }

  if (disposition >= FALLS_BACK_INSIDE) {
    return 'goodGap';
  }

  if (disposition > -FALLS_BACK_INSIDE) {
    return 'neutral';
  }

  return disposition > -JOINS_SIDE_AT ? 'evilGap' : 'evil';
}

/** A disposition with its sign: "+80", "0" or "−20". */
export const signed = (disposition: number) => (disposition > 0 ? `+${disposition}` : disposition < 0 ? `−${-disposition}` : '0');

/** A side as the glossary names it: neutral is on neither side. */
export const sideText = (side: Side) => (side === 'neutral' ? 'neutral' : `${side} side`);

/** Who leads `faction` now, with their state when they are not active, such as who dominates them. */
export function leaderText(faction: FactionSnapshot, snapshot: RunSnapshot): string {
  if (faction.leader === null) {
    return 'No leader';
  }

  const leader = snapshot.characters.find((c) => c.id === faction.leader);
  if (leader === undefined) {
    return `Led by ${faction.leader}`;
  }

  return leader.state === 'active' ? `Led by ${leader.name}` : `Led by ${leader.name}, ${stateText(leader, snapshot)}`;
}
