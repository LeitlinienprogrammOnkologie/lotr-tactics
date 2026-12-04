// What Fate can do with her points, and the panel's and the cards' words for them and for the anchors (design §3, §11), as pure
// functions. Which of the two prices a scenario has is in its snapshot: with `fate.odds`, whole points on hinges, and without,
// percentage points on any anchor. Every chance, and what a withdrawal would return, is the core's. Which points the panel
// offers (`canEverPlace`, `whyNotPlace`) is worked out here from the snapshot, so `npm run golden` holds it to the core's rules.
import type { AnchorSnapshot, FateSnapshot, OddsSnapshot, PlacementSnapshot } from '../core/types.ts';
import { isToCome, type AnchorGroup, type Follower, type Soon } from './anchors.ts';

export const percent = (p: number) => `${Math.round(p * 1000) / 10}%`;

/** Whether Fate can place on `anchor` at all: only on hinges where the odds price her points. */
export const canEverPlace = (anchor: AnchorSnapshot, fate: FateSnapshot) => fate.odds === undefined || anchor.hinge === true;

/** The placements that shift `anchor` now, or will once their day comes. */
const standingOn = (anchor: AnchorSnapshot) => anchor.placements.filter((p) => p.state === 'standing' || p.state === 'pending');

/** Whether a withdrawal from `anchor` would take anything back. */
export const canWithdraw = (anchor: AnchorSnapshot) => standingOn(anchor).length > 0;

/**
 * Why the core would refuse a point for (+1) or against (−1) `anchor`, a hinge yet to roll, where the odds price Fate's points,
 * or that it would only lock the point there. Null if a point can be placed.
 */
export function whyNotPlace(anchor: AnchorSnapshot, fate: FateSnapshot, point: 1 | -1): string | null {
  const standing = standingOn(anchor).reduce((sum, p) => sum + p.shift, 0);
  if (anchor.passed) {
    return 'It can no longer come to pass';
  }

  if (standing * point < 0) {
    return `Points ${standing > 0 ? 'for' : 'against'} it stand here: withdraw them first`;
  }

  if (fate.odds !== undefined && Math.abs(standing) >= fate.odds.limit) {
    return `At most ${fate.odds.limit} points can stand on one hinge`;
  }

  return fate.free < 1 ? 'No fate point is free' : null;
}

/** Whether early points count for more than others. A scenario may give them no bonus, with a factor of 1. */
const hasBonus = ({ earlyFactor }: OddsSnapshot) => earlyFactor > 1;

/**
 * A hinge's chance now and once the early bonus counts for every point on it, or null while none stands there, where the scenario
 * gives no bonus, or if the hinge can no longer roll.
 */
export function chancesText(anchor: AnchorSnapshot, odds: OddsSnapshot): string | null {
  const standing = standingOn(anchor);
  if (anchor.earlyProbability === undefined || standing.length === 0 || anchor.passed || !hasBonus(odds)) {
    return null;
  }

  const now = `${percent(anchor.probability)} now`;
  return anchor.earlyProbability === anchor.probability
    ? `${now}, with every point on it counting as early`
    : `${now}, ${percent(anchor.earlyProbability)} once every point on it counts as early, from day ${Math.max(...standing.map((p) => p.tick)) + odds.earlyDays}`;
}

/** The button that withdraws, with what that would do, where the odds price the points. */
export const withdrawText = ({ withdrawal }: AnchorSnapshot) =>
  withdrawal === undefined ? 'Withdraw' : `Withdraw: returns ${withdrawal.returns}${withdrawal.loses > 0 ? `, loses ${withdrawal.loses}` : ''}`;

const placementState: Record<PlacementSnapshot['state'], string> = {
  pending: 'pending',
  standing: 'standing',
  spent: 'spent',
  refunded: 'refunded',
  locked: 'locked',
  tooLate: 'too late',
  overBudget: 'over budget',
};

/** A placement with the day it was made, and what became of it. */
export function describePlacement(p: PlacementSnapshot): string {
  const lost = p.lost ?? 0;
  const state = lost === 0 ? placementState[p.state] : lost === p.cost ? 'lost' : `${p.cost - lost} refunded, ${lost} lost`;
  return `${p.shift > 0 ? '+' : ''}${p.shift} on day ${p.tick} · ${state}`;
}

const rollsText = (inDays: number) => (inDays === 1 ? 'rolls in the day ahead' : `rolls in ${inDays} days`);

/** What came of `anchor`, or that it's about to roll, as the worker's lookahead has it: `inDays` is from there, if it's near. */
export function rollText(anchor: AnchorSnapshot, inDays: number | undefined): string {
  if (anchor.rolledOn !== null) {
    return anchor.fired ? `Came to pass on day ${anchor.rolledOn}` : `Did not come to pass (day ${anchor.rolledOn})`;
  }

  return inDays === undefined ? 'Still to come' : `It ${rollsText(inDays)}`;
}

/** `rollText` with what the scenario's dates and the other anchors say of one that isn't about to roll. The slices' panel doesn't. */
export function whenText(anchor: AnchorSnapshot, inDays: number | undefined): string {
  if (anchor.rolledOn === null && inDays === undefined) {
    if (anchor.passed) {
      return 'It can no longer come to pass';
    }

    if (anchor.opens !== undefined) {
      return `Not before day ${anchor.opens}`;
    }
  }

  return rollText(anchor, inDays);
}

/** How many anchors fold under another, and the first of them about to roll. */
export function followersText(followers: readonly Follower[], soon: Soon): string {
  const count = followers.length === 1 ? '1 follows from it' : `${followers.length} follow from it`;
  const next = followers
    .map(({ anchor }) => ({ name: anchor.name, inDays: soon.get(anchor.id) ?? Infinity }))
    .reduce((a, b) => (b.inDays < a.inDays ? b : a));
  return next.inDays === Infinity ? count : `${count}: ${next.name} ${rollsText(next.inDays)}`;
}

/** How much of an arc is still to come. */
export function toComeText(group: AnchorGroup): string {
  const toCome = group.families.flatMap((f) => [f.anchor, ...f.followers.map((x) => x.anchor)]).filter(isToCome);
  const hinges = toCome.filter((a) => a.hinge).length;
  return toCome.length === 0
    ? 'over'
    : `${toCome.length} to come, ${hinges === 0 ? 'no hinge' : hinges === 1 ? '1 of them a hinge' : `${hinges} of them hinges`}`;
}

/**
 * What a point does where the odds price them, and what it costs to take them back: what the scenario's share of them doesn't
 * return, rounded up, so with a half a single point is lost whole.
 */
export const priceText = (odds: OddsSnapshot) =>
  `A point ${odds.perPoint === 2 ? "doubles or halves a hinge's odds" : `multiplies or divides a hinge's odds by ${odds.perPoint}`}, ` +
  `and at most ${odds.limit} stand on one. ` +
  (hasBonus(odds) ? `Points that have stood for ${odds.earlyDays} days when it rolls count ${odds.earlyFactor} times. ` : '') +
  withdrawalText(odds.withdrawalReturns);

/** What taking points back loses, where a withdrawal returns `returns` of those placed before its day. */
function withdrawalText(returns: number): string {
  if (returns === 1) {
    return 'Taken back, they all come back.';
  }

  const lost = returns === 0 ? 'all of them are lost' : `${returns === 0.5 ? 'half' : percent(1 - returns)} of them are lost, rounded up`;
  return `Taken back after the day they were placed, ${lost}.`;
}
