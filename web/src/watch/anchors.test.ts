import assert from 'node:assert/strict';
import { test } from 'node:test';
import type { AnchorSnapshot } from '../core/types.ts';
import { groupsOf } from './anchors.ts';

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

/** The groups in brief: each arc with its families, and those each family folds, with a dot for each step from its head. */
const brief = (anchors: AnchorSnapshot[], soon: [string, number][] = []) =>
  groupsOf(anchors, new Map(soon)).map((g) => [
    g.arc,
    ...g.families.map((f) => [f.anchor.id, ...f.followers.map((x) => '.'.repeat(x.depth) + x.anchor.id)].join(' ')),
  ]);

test('every anchor is in the group of its arc, in the order the scenario brings them, and those without one are a group of their own', () => {
  assert.deepEqual(brief([hinge('turn', { arc: 'The road' }), anchor('omen'), anchor('storm', { arc: 'The siege' }), anchor('ford', { arc: 'The road' })]), [
    ['The road', 'turn', 'ford'],
    [null, 'omen'],
    ['The siege', 'storm'],
  ]);
  assert.deepEqual(brief([anchor('one'), hinge('two')]), [[null, 'one', 'two']]);
  assert.deepEqual(brief([]), []);
});

test('an anchor folds under the one it follows, and so does what follows that, but a hinge stands by itself', () => {
  assert.deepEqual(
    brief([
      anchor('ride', { follows: 'elves' }),
      hinge('elves'),
      anchor('rider', { follows: 'elves' }),
      anchor('ford', { follows: 'ride' }),
      hinge('healing'),
      hinge('search', { follows: 'healing' }),
      anchor('dawn', { follows: 'search' }),
      anchor('bargain'),
      anchor('word', { follows: 'bargain' }),
    ]),
    [[null, 'elves .ride ..ford .rider', 'healing', 'search .dawn', 'bargain .word']],
  );
});

test('an anchor of another arc than the one it follows stands by itself in its own', () => {
  assert.deepEqual(
    brief([hinge('search', { arc: 'Rohan' }), anchor('dawn', { arc: 'Rohan', follows: 'search' }), anchor('trees', { arc: 'The Ents', follows: 'dawn' })]),
    [
      ['Rohan', 'search .dawn'],
      ['The Ents', 'trees'],
    ],
  );
});

test('near ones come first: those about to roll, those that can, those whose dates are to come, and last those that rolled or never will', () => {
  const arc = [
    anchor('rolled', { rolledOn: 3, fired: true }),
    anchor('spring', { opens: 160 }),
    anchor('winter', { opens: 99 }),
    anchor('waits'),
    anchor('too-late', { passed: true }),
    anchor('waits-too'),
    anchor('tomorrow'),
    anchor('today'),
  ];
  const soon: [string, number][] = [
    ['tomorrow', 2],
    ['today', 1],
  ];
  assert.deepEqual(brief(arc, soon), [[null, 'today', 'tomorrow', 'waits', 'waits-too', 'winter', 'spring', 'rolled', 'too-late']]);
});

test('an arc is as near as the nearest of its anchors, so one that is over comes last', () => {
  const over = anchor('gone', { arc: 'The road', rolledOn: 20 });
  const spring = anchor('march', { arc: 'Rohan', opens: 160 });
  assert.deepEqual(brief([over, spring, anchor('claim', { arc: 'The Ring' })]), [['The Ring', 'claim'], ['Rohan', 'march'], ['The road', 'gone']]);
  assert.deepEqual(brief([over, spring, anchor('claim', { arc: 'The Ring' })], [['march', 1]])[0], ['Rohan', 'march']);
});

test('what folds under an anchor brings it forward once it is about to roll, or once the anchor itself has rolled', () => {
  const ride = anchor('ride', { follows: 'elves' });
  const others = [anchor('waits'), hinge('spring', { opens: 160 }), anchor('march', { follows: 'spring' })];
  assert.deepEqual(brief([...others, hinge('elves', { rolledOn: 4, fired: true }), ride]), [[null, 'waits', 'elves .ride', 'spring .march']]);
  assert.deepEqual(brief([...others, hinge('elves', { rolledOn: 4 }), { ...ride, passed: true }]), [[null, 'waits', 'spring .march', 'elves .ride']]);
  assert.deepEqual(brief(others, [['march', 2]]), [[null, 'spring .march', 'waits']]);
});
