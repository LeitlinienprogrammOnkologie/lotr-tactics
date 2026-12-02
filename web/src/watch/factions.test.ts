import assert from 'node:assert/strict';
import { test } from 'node:test';
import type { CharacterSnapshot, FactionSnapshot, RunSnapshot } from '../core/types.ts';
import { barPosition, leaderText, marks, signed, sideText, zoneOf } from './factions.ts';

const character = (id: string, name: string, state: CharacterSnapshot['state'] = 'active', dominatedBy: string | null = null): CharacterSnapshot => ({
  id,
  name,
  faction: null,
  state,
  dominatedBy,
  will: 50,
  hope: 50,
  ratings: { prowess: 5, stealth: 5, perception: 5, leadership: 5, persuasion: 5 },
  items: [],
});
const faction = (leader: string | null, disposition = 80): FactionSnapshot => ({ id: 'realm', name: 'The realm', side: 'good', disposition, dispositions: [], leader });
const snapshot = (characters: CharacterSnapshot[]): RunSnapshot => ({
  tick: 0,
  date: '23 September 3018',
  endedBy: null,
  companies: [],
  armies: [],
  places: [],
  sides: [],
  hostility: [],
  factions: [],
  characters,
  anchors: [],
  fate: { budget: 0, free: 0, spent: 0, refunded: 0, locked: 0 },
  incidents: { spent: [], cooldowns: [], commonsMet: [], delays: [] },
});

test('a disposition sits along the bar from the evil end at -100 to the good end at +100, and no further', () => {
  assert.deepEqual([-100, -60, 0, 30, 100].map(barPosition), [0, 0.2, 0.5, 0.65, 1]);
  assert.equal(barPosition(-140), 0);
  assert.equal(barPosition(120), 1);
});

test('the bar is marked where a faction joins a side, at ±60, and where it falls back to neutral, inside ±30', () => {
  assert.deepEqual(
    marks.map((m) => [m.disposition, m.at, m.joins]),
    [
      [-60, 0.2, true],
      [-30, 0.35, false],
      [30, 0.65, false],
      [60, 0.8, true],
    ],
  );
});

test('a disposition is in the zone of a side from ±60, in a gap from ±30, where a side holds, and neutral inside ±30', () => {
  assert.deepEqual(
    [100, 60, 59, 30, 29, 0, -29, -30, -59, -60, -100].map(zoneOf),
    ['good', 'good', 'goodGap', 'goodGap', 'neutral', 'neutral', 'neutral', 'evilGap', 'evilGap', 'evil', 'evil'],
  );
});

test('a disposition is written with its sign, and a side as the glossary names it', () => {
  assert.deepEqual([80, 0, -20].map(signed), ['+80', '0', '−20']);
  assert.deepEqual((['good', 'evil', 'neutral'] as const).map(sideText), ['good side', 'evil side', 'neutral']);
});

test("a faction's leader is named, with their state when they are not active, and who dominates them", () => {
  const king = character('king', 'The king', 'subdued', 'counsellor');
  const counsellor = character('counsellor', 'The counsellor');
  const heir = character('heir', 'The heir');
  const run = snapshot([king, counsellor, heir, character('captive', 'The captive', 'subdued')]);
  assert.equal(leaderText(faction('heir'), run), 'Led by The heir');
  assert.equal(leaderText(faction('king'), run), 'Led by The king, dominated by The counsellor');
  assert.equal(leaderText(faction('captive'), run), 'Led by The captive, subdued, held captive');
  assert.equal(leaderText(faction(null), run), 'No leader');
});
