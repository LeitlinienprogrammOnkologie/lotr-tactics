import assert from 'node:assert/strict';
import { test } from 'node:test';
import type { FactionSnapshot, SideSnapshot } from '../core/types.ts';
import { factionColours, NO_FACTION, sideColours } from './theme.ts';

const faction = (id: string, side: string): FactionSnapshot => ({ id, name: id, side, disposition: 0, dispositions: [], leader: null });
const twoSides: SideSnapshot[] = [
  { id: 'good', name: 'good' },
  { id: 'evil', name: 'evil' },
];
const threeSides: SideSnapshot[] = [
  { id: 'crown', name: 'the Crown' },
  { id: 'marches', name: 'the Marches' },
  { id: 'ashen', name: 'the Ashen Horde' },
];

test("a faction with a colour of its own keeps it whatever side it is on, and any other takes its side's as it changes", () => {
  const neutral = factionColours([faction('fangorn', 'neutral'), faction('west', 'good'), faction('woods', 'neutral')], twoSides);
  const joined = factionColours([faction('fangorn', 'good'), faction('west', 'good'), faction('woods', 'good')], twoSides);
  assert.equal(neutral.get('fangorn'), joined.get('fangorn'));
  assert.equal(neutral.get('woods'), NO_FACTION);
  assert.notEqual(joined.get('woods'), NO_FACTION);
  assert.notEqual(joined.get('woods'), joined.get('west'));
});

test("sides take colours in the order they are declared: the first the good side's blue, the second the evil side's red", () => {
  assert.deepEqual([...sideColours(twoSides)], [
    ['good', '#2f6db5'],
    ['evil', '#b3261e'],
  ]);
  const three = sideColours(threeSides);
  assert.deepEqual([three.get('crown'), three.get('marches')], ['#2f6db5', '#b3261e']);
  assert.equal(new Set(three.values()).size, 3);
  assert.ok(![...three.values()].includes(NO_FACTION));
});

test("a faction with no colour of its own takes its side's colour, whatever the side is called", () => {
  const sides = sideColours(threeSides);
  const colours = factionColours([faction('vellmark', 'crown'), faction('sorrin', 'marches'), faction('cinderhorde', 'ashen'), faction('quillmere', 'neutral')], threeSides);
  assert.deepEqual(
    ['vellmark', 'sorrin', 'cinderhorde', 'quillmere'].map((id) => colours.get(id)),
    [sides.get('crown'), sides.get('marches'), sides.get('ashen'), NO_FACTION],
  );
  // A second faction on a side takes another colour from that side's palette, not the first's again.
  const two = factionColours([faction('a', 'ashen'), faction('b', 'ashen')], threeSides);
  assert.equal(two.get('a'), sides.get('ashen'));
  assert.notEqual(two.get('b'), two.get('a'));
  assert.ok(![...sides.values()].includes(two.get('b')!));
});
