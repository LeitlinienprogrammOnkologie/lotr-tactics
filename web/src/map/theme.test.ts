import assert from 'node:assert/strict';
import { test } from 'node:test';
import type { FactionSnapshot, Side } from '../core/types.ts';
import { factionColours, NO_FACTION } from './theme.ts';

const faction = (id: string, side: Side): FactionSnapshot => ({ id, name: id, side, disposition: 0, dispositions: [], leader: null });

test("a faction with a colour of its own keeps it whatever side it is on, and any other takes its side's as it changes", () => {
  const neutral = factionColours([faction('fangorn', 'neutral'), faction('west', 'good'), faction('woods', 'neutral')]);
  const joined = factionColours([faction('fangorn', 'good'), faction('west', 'good'), faction('woods', 'good')]);
  assert.equal(neutral.get('fangorn'), joined.get('fangorn'));
  assert.equal(neutral.get('woods'), NO_FACTION);
  assert.notEqual(joined.get('woods'), NO_FACTION);
  assert.notEqual(joined.get('woods'), joined.get('west'));
});
