import assert from 'node:assert/strict';
import { test } from 'node:test';
import type { AnchorSnapshot, FateSnapshot, OddsSnapshot, PlacementSnapshot } from '../core/types.ts';
import { groupsOf } from './anchors.ts';
import {
  canEverPlace,
  canWithdraw,
  chancesText,
  describePlacement,
  followersText,
  priceText,
  rollText,
  toComeText,
  whenText,
  whyNotPlace,
  withdrawText,
} from './fate.ts';

const odds: OddsSnapshot = { perPoint: 2, limit: 4, earlyDays: 30, earlyFactor: 1.5, withdrawalReturns: 0.5 };
const fate = (more: Partial<FateSnapshot> = {}): FateSnapshot => ({ budget: 12, free: 12, spent: 0, refunded: 0, locked: 0, odds, ...more });
const anchor = (id: string, more: Partial<AnchorSnapshot> = {}): AnchorSnapshot => ({
  id,
  name: `The ${id}`,
  rolledOn: null,
  fired: false,
  probability: 1,
  placements: [],
  ...more,
});
const hinge = (id: string, more: Partial<AnchorSnapshot> = {}): AnchorSnapshot =>
  anchor(id, { hinge: true, probability: 0.75, earlyProbability: 0.75, ...more });
const placed = (shift: number, tick: number, more: Partial<PlacementSnapshot> = {}): PlacementSnapshot => ({
  shift,
  tick,
  cost: Math.abs(shift),
  state: 'standing',
  settledOn: null,
  ...more,
});

test('Fate can place on any anchor with percentage points, and only on hinges where the odds price them', () => {
  const { odds: _, ...percentages } = fate();
  assert.deepEqual([hinge('turn'), anchor('omen')].map((a) => canEverPlace(a, fate())), [true, false]);
  assert.deepEqual([hinge('turn'), anchor('omen')].map((a) => canEverPlace(a, percentages)), [true, true]);
});

test('a point is offered for a hinge and against it, unless none is free, the hinge is full, or the other way stands there', () => {
  const why = (a: AnchorSnapshot, f = fate()) => [whyNotPlace(a, f, -1), whyNotPlace(a, f, +1)];
  assert.deepEqual(why(hinge('turn')), [null, null]);
  assert.deepEqual(why(hinge('turn'), fate({ free: 0 })), ['No fate point is free', 'No fate point is free']);
  assert.deepEqual(why(hinge('turn', { placements: [placed(+1, 0), placed(+2, 3)] })), ['Points for it stand here: withdraw them first', null]);
  assert.deepEqual(why(hinge('turn', { placements: [placed(-1, 0)] })), [null, 'Points against it stand here: withdraw them first']);
  assert.deepEqual(why(hinge('turn', { placements: [placed(+3, 0), placed(+1, 3)] })), [
    'Points for it stand here: withdraw them first',
    'At most 4 points can stand on one hinge',
  ]);
  // What was withdrawn no longer stands there.
  assert.deepEqual(why(hinge('turn', { placements: [placed(-4, 0, { state: 'refunded', settledOn: 1, lost: 2 })] })), [null, null]);
  assert.deepEqual(why(hinge('turn', { passed: true })), ['It can no longer come to pass', 'It can no longer come to pass']);
});

test('a hinge with points on it says its chance now and once they all count as early, from the day the last of them does', () => {
  assert.equal(chancesText(hinge('turn'), odds), null);
  assert.equal(
    chancesText(hinge('turn', { probability: 0.8571, earlyProbability: 0.8946, placements: [placed(+1, 4), placed(+1, 9)] }), odds),
    '85.7% now, 89.5% once every point on it counts as early, from day 39',
  );
  assert.equal(
    chancesText(hinge('turn', { probability: 0.8946, earlyProbability: 0.8946, placements: [placed(+1, 4)] }), odds),
    '89.5% now, with every point on it counting as early',
  );
  assert.equal(chancesText(hinge('turn', { rolledOn: 8, earlyProbability: undefined, placements: [placed(+1, 4, { state: 'spent', settledOn: 8 })] }), odds), null);
});

test('withdrawing says what would come back and what would be lost', () => {
  assert.equal(withdrawText(hinge('turn')), 'Withdraw');
  assert.equal(withdrawText(hinge('turn', { withdrawal: { returns: 3, loses: 0 } })), 'Withdraw: returns 3');
  assert.equal(withdrawText(hinge('turn', { withdrawal: { returns: 2, loses: 1 } })), 'Withdraw: returns 2, loses 1');
  assert.equal(withdrawText(hinge('turn', { withdrawal: { returns: 0, loses: 1 } })), 'Withdraw: returns 0, loses 1');
});

test('a placement says when it was made and what became of it, with what its withdrawal lost', () => {
  assert.deepEqual(
    [
      placed(+10, 3),
      placed(-50, 1, { state: 'refunded', settledOn: 2 }),
      placed(-3, 0, { state: 'refunded', settledOn: 3, lost: 2 }),
      placed(+1, 4, { state: 'refunded', settledOn: 9, lost: 1 }),
      placed(+2, 4, { state: 'locked' }),
    ].map(describePlacement),
    ['+10 on day 3 · standing', '-50 on day 1 · refunded', '-3 on day 0 · 1 refunded, 2 lost', '+1 on day 4 · lost', '+2 on day 4 · locked'],
  );
});

test("an anchor says when it rolls as far as is known, or what came of it, and in the slices' words nothing of its dates", () => {
  assert.equal(whenText(anchor('omen'), undefined), 'Still to come');
  assert.equal(whenText(anchor('omen'), 1), 'It rolls in the day ahead');
  assert.equal(whenText(anchor('omen'), 2), 'It rolls in 2 days');
  assert.equal(whenText(anchor('omen', { rolledOn: 7, fired: true }), undefined), 'Came to pass on day 7');
  assert.equal(whenText(anchor('omen', { rolledOn: 7 }), undefined), 'Did not come to pass (day 7)');
  assert.equal(whenText(anchor('omen', { opens: 160 }), undefined), 'Not before day 160');
  assert.equal(whenText(anchor('omen', { opens: 5 }), 2), 'It rolls in 2 days');
  assert.equal(whenText(anchor('omen', { passed: true }), undefined), 'It can no longer come to pass');
  assert.equal(rollText(anchor('omen', { opens: 160 }), undefined), 'Still to come');
  assert.equal(rollText(anchor('omen', { opens: 160 }), 2), 'It rolls in 2 days');
});

test('what folds under an anchor is counted, with the first of it that is about to roll', () => {
  const [family] = groupsOf([hinge('elves', { rolledOn: 2, fired: true }), anchor('ride', { follows: 'elves' }), anchor('ford', { follows: 'ride' })], new Map())[0].families;
  assert.equal(followersText(family.followers, new Map()), '2 follow from it');
  assert.equal(followersText(family.followers.slice(0, 1), new Map()), '1 follows from it');
  assert.equal(
    followersText(
      family.followers,
      new Map([
        ['ride', 2],
        ['ford', 1],
      ]),
    ),
    '2 follow from it: The ford rolls in the day ahead',
  );
  assert.equal(followersText(family.followers, new Map([['ride', 2]])), '2 follow from it: The ride rolls in 2 days');
});

test('an arc says how many of its anchors are still to come, and how many of those are hinges', () => {
  const text = (...anchors: AnchorSnapshot[]) => toComeText(groupsOf(anchors, new Map())[0]);
  assert.equal(text(hinge('elves'), anchor('ride', { follows: 'elves' }), hinge('beds')), '3 to come, 2 of them hinges');
  assert.equal(text(hinge('elves'), anchor('ride', { follows: 'elves' }), hinge('beds', { rolledOn: 7 })), '2 to come, 1 of them a hinge');
  assert.equal(text(anchor('claim'), hinge('beds', { passed: true })), '1 to come, no hinge');
  assert.equal(text(hinge('beds', { rolledOn: 7 }), anchor('raid', { passed: true })), 'over');
});

test('the price says what a point does, how many can stand on a hinge, when they count as early and what taking them back costs', () => {
  assert.equal(
    priceText(odds),
    "A point doubles or halves a hinge's odds, and at most 4 stand on one. " +
      'Points that have stood for 30 days when it rolls count 1.5 times. Taken back after the day they were placed, half of them are lost, rounded up.',
  );
  assert.match(priceText({ ...odds, perPoint: 3 }), /^A point multiplies or divides a hinge's odds by 3, and /);
});

test('what taking points back loses is read from the share the scenario says a withdrawal returns', () => {
  const lost = (withdrawalReturns: number) => priceText({ ...odds, withdrawalReturns }).replace(/^.* stand on one\. Points .* times\. /, '');
  assert.equal(lost(0.75), 'Taken back after the day they were placed, 25% of them are lost, rounded up.');
  assert.equal(lost(0.7), 'Taken back after the day they were placed, 30% of them are lost, rounded up.');
  assert.equal(lost(0), 'Taken back after the day they were placed, all of them are lost.');
  assert.equal(lost(1), 'Taken back, they all come back.');
});

test('where the scenario gives early points no bonus, nothing is said of one', () => {
  const noBonus = { ...odds, earlyFactor: 1 };
  assert.equal(
    priceText(noBonus),
    "A point doubles or halves a hinge's odds, and at most 4 stand on one. Taken back after the day they were placed, half of them are lost, rounded up.",
  );
  assert.equal(chancesText(hinge('turn', { probability: 0.8571, earlyProbability: 0.8571, placements: [placed(+1, 4)] }), noBonus), null);
});

test('a hinge that can no longer roll has no chances to say, though its points can still be taken back', () => {
  const passed = hinge('turn', { passed: true, probability: 0.8571, earlyProbability: 0.8946, placements: [placed(+1, 4)] });
  assert.equal(chancesText(passed, odds), null);
  assert.equal(canWithdraw(passed), true);
});
