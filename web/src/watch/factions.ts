// A faction as the faction panel shows it (design §5, §11): its side, its leader, with the state they are in when that
// is not active, since a leader's state decides where they pull their faction, and its leaning across the sides. With
// exactly two sides hostile to each other, a faction's disposition is one number (ADR-0009), shown on one bar from -100,
// the second side's end on the left, to +100, the first side's end on the right, marked where a faction joins a side
// (±60) and where one on a side falls back to neutral (inside ±30). With more sides, or two at peace, it is shown on a
// bar for each side, from -100 to +100 toward that side, marked at +30 and +60.
import { twoHostileSides } from '../core/sides.ts';
import type { FactionSnapshot, RunSnapshot, SideSnapshot } from '../core/types.ts';
import { stateText } from './states.ts';

// These mirror the core's thresholds in src/LotrTactics.Core/Factions/Side.cs, which the snapshot doesn't carry:
// Dispositions.Highest, Dispositions.JoinsSideAt and Dispositions.FallsBackInside. Change them together.

/** How far a disposition goes either way, as `Dispositions.Highest`. */
export const DISPOSITION_LIMIT = 100;

/** A faction joins a side when its disposition toward it reaches this, as `Dispositions.JoinsSideAt`. */
export const JOINS_SIDE_AT = 60;

/**
 * A faction on a side falls back to neutral when its disposition toward its side comes inside this, as
 * `Dispositions.FallsBackInside`.
 */
export const FALLS_BACK_INSIDE = 30;

/** Where `disposition` sits along a bar: 0 at -100, 0.5 at 0, and 1 at +100. */
export function barPosition(disposition: number): number {
  const kept = Math.min(Math.max(disposition, -DISPOSITION_LIMIT), DISPOSITION_LIMIT);
  return (kept + DISPOSITION_LIMIT) / (2 * DISPOSITION_LIMIT);
}

const mark = (disposition: number) => ({ disposition, at: barPosition(disposition), joins: Math.abs(disposition) === JOINS_SIDE_AT });

/** The marks on the one bar between two sides, left to right, each where it sits and whether a faction joins a side there. */
export const marks = [-JOINS_SIDE_AT, -FALLS_BACK_INSIDE, FALLS_BACK_INSIDE, JOINS_SIDE_AT].map(mark);

/** The marks on a side's own bar: where one on the side falls back to neutral, and where a faction joins it. */
export const sideMarks = [FALLS_BACK_INSIDE, JOINS_SIDE_AT].map(mark);

/**
 * The threshold zone a disposition is in on the one bar between two sides. At ±60 or beyond, a faction joins that side
 * or stays on it: the first side at +60, the second at -60. In the gap, from ±30 up to ±60, a faction on that side stays
 * on it and a neutral one stays neutral. Inside ±30, a faction on either side falls back to neutral.
 */
export type Zone = 'second' | 'secondGap' | 'neutral' | 'firstGap' | 'first';

export function zoneOf(disposition: number): Zone {
  if (disposition >= JOINS_SIDE_AT) {
    return 'first';
  }

  if (disposition >= FALLS_BACK_INSIDE) {
    return 'firstGap';
  }

  if (disposition > -FALLS_BACK_INSIDE) {
    return 'neutral';
  }

  return disposition > -JOINS_SIDE_AT ? 'secondGap' : 'second';
}

/**
 * How a faction leans across the sides: along one bar between two sides hostile to each other, its disposition toward
 * the first, if toward the second it is its negative, as it is unless it moved while the two were at peace; or toward each side on a bar of its own, in the order the sides are declared, marking the side it is on.
 */
export type Leaning =
  | { kind: 'between'; first: SideSnapshot; second: SideSnapshot; disposition: number }
  | { kind: 'perSide'; bars: { side: SideSnapshot; disposition: number; on: boolean }[] };

export function leaningOf(faction: FactionSnapshot, run: Pick<RunSnapshot, 'sides' | 'hostility'>): Leaning {
  const toward = (side: SideSnapshot) => faction.dispositions.find((d) => d.side === side.id)?.disposition ?? 0;
  const [first, second] = run.sides;
  if (twoHostileSides(run) && toward(second) === -toward(first)) {
    return { kind: 'between', first, second, disposition: toward(first) };
  }

  return { kind: 'perSide', bars: run.sides.map((side) => ({ side, disposition: toward(side), on: faction.side === side.id })) };
}

/** A side's name with "the" before it once: "the good side", "the Crown side". */
export const theSide = (side: SideSnapshot): string => (/^the /i.test(side.name) ? `${side.name} side` : `the ${side.name} side`);

/** A disposition with its sign: "+80", "0" or "−20". */
export const signed = (disposition: number) => (disposition > 0 ? `+${disposition}` : disposition < 0 ? `−${-disposition}` : '0');

/**
 * The most factions the panel shows whole, each with its bars and its leader below its name. A run of more, such as the
 * War of the Ring's 21, shows each on a line of its own, grouped by side, so the panel leaves room for Fate's.
 */
export const SHOWN_WHOLE = 8;

/** Whether the run has more factions than the panel shows whole. */
export const crowded = (snapshot: Pick<RunSnapshot, 'factions'>): boolean => snapshot.factions.length > SHOWN_WHOLE;

/** The factions on a side, or on none: `side` is undefined for the neutral. */
export interface FactionGroup {
  side: SideSnapshot | undefined;
  factions: FactionSnapshot[];
}

/**
 * The factions grouped by the side they are on, in the order the sides are declared and the neutral last, each group in
 * the order the factions are declared. A side no faction is on has no group.
 */
export function factionGroups(snapshot: Pick<RunSnapshot, 'factions' | 'sides'>): FactionGroup[] {
  const groups: FactionGroup[] = [...snapshot.sides, undefined].map((side) => ({
    side,
    factions: snapshot.factions.filter((f) => (side === undefined ? !snapshot.sides.some((s) => s.id === f.side) : f.side === side.id)),
  }));
  return groups.filter((group) => group.factions.length > 0);
}

/** What a faction's line tells of its leader: who they are only when they are not active, since that pulls the faction. */
export function leaderNote(faction: FactionSnapshot, snapshot: RunSnapshot): string | null {
  const leader = snapshot.characters.find((c) => c.id === faction.leader);
  return leader === undefined || leader.state === 'active' ? null : leaderText(faction, snapshot);
}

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
