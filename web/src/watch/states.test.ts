import assert from 'node:assert/strict';
import { test } from 'node:test';
import type { CharacterSnapshot, RunSnapshot } from '../core/types.ts';
import { allegianceText, describe, stateText } from './states.ts';

const character = (id: string, name: string, state: CharacterSnapshot['state'] = 'active', dominatedBy: string | null = null): CharacterSnapshot => ({
  id,
  name,
  faction: null,
  side: 'neutral',
  state,
  dominatedBy,
  will: 50,
  hope: 50,
  ratings: { prowess: 5, stealth: 5, perception: 5, leadership: 5, persuasion: 5 },
  items: [],
});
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

test('a dominated character is "dominated by" their dominator, by name, and anyone else is in their state', () => {
  const king = character('king', 'The king', 'subdued', 'counsellor');
  const captive = character('captive', 'The captive', 'subdued');
  const run = snapshot([king, character('counsellor', 'The counsellor'), captive]);
  assert.equal(stateText(king, run), 'dominated by The counsellor');
  assert.equal(stateText(captive, run), 'subdued, held captive');
  assert.equal(stateText(run.characters[1], run), 'active');
  assert.equal(describe('gaveUp'), 'gave up');
});

test('a dominator the snapshot does not hold is named by their id', () => {
  const king = character('king', 'The king', 'subdued', 'counsellor');
  assert.equal(stateText(king, snapshot([king])), 'dominated by counsellor');
});

test('who a character stands with names their faction and the side they are on, and one in no faction their own side', () => {
  const sides = [
    { id: 'west', name: 'the West' },
    { id: 'shadow', name: 'the Shadow' },
  ];
  const wizard = { ...character('wizard', 'The wizard'), side: 'west' };
  const turned = { ...character('hermit', 'The hermit', 'corrupted'), side: 'shadow' };
  const warden = { ...character('warden', 'The warden'), faction: 'realm', side: 'west' };
  const run = {
    ...snapshot([wizard, turned, warden, character('beast', 'The beast')]),
    sides,
    factions: [{ id: 'realm', name: 'The realm', side: 'west', dispositions: [], leader: null }],
  };
  assert.deepEqual(run.characters.map((c) => allegianceText(c, run)), [
    'In no faction, the West side',
    'In no faction, the Shadow side',
    'The realm, the West side',
    'In no faction, neutral',
  ]);
});
