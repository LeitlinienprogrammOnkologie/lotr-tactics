import assert from 'node:assert/strict';
import { test } from 'node:test';
import type { ArmySnapshot, FactionSnapshot, RunSnapshot } from '../core/types.ts';
import { battlePlaces } from './battles.ts';

const faction = (id: string, side: string): FactionSnapshot => ({ id, name: id, side, disposition: 0, dispositions: [], leader: null });
const army = (id: string, of: string, place: string): ArmySnapshot => ({
  id,
  name: id,
  faction: of,
  strength: 1000,
  morale: 1,
  leader: null,
  position: { kind: 'atPlace', place },
});

/** Two allied realms and a horde hostile to both, with a neutral lake folk. */
const war = (armies: ArmySnapshot[], hostility: [string, string][] = [['crown', 'ashen'], ['marches', 'ashen']]): RunSnapshot => ({
  tick: 3,
  date: '',
  endedBy: null,
  companies: [],
  armies,
  places: [],
  sides: [
    { id: 'crown', name: 'the Crown' },
    { id: 'marches', name: 'the Marches' },
    { id: 'ashen', name: 'the Ashen Horde' },
  ],
  hostility,
  factions: [faction('vellmark', 'crown'), faction('sorrin', 'marches'), faction('cinderhorde', 'ashen'), faction('quillmere', 'neutral')],
  characters: [],
  anchors: [],
  fate: { budget: 0, free: 0, spent: 0, refunded: 0, locked: 0 },
  incidents: { spent: [], cooldowns: [], commonsMet: [], delays: [] },
});

test('a battle is fought where armies of two hostile sides stand, and not where allies stand together', () => {
  const armies = [
    army('guard', 'vellmark', 'gate'),
    army('spears', 'sorrin', 'gate'),
    army('host', 'cinderhorde', 'gate'),
    army('guard2', 'vellmark', 'keep'),
    army('spears2', 'sorrin', 'keep'),
    army('raiders', 'cinderhorde', 'marsh'),
    army('fisherfolk', 'quillmere', 'marsh'),
  ];
  assert.deepEqual([...battlePlaces(war(armies))], ['gate']);
});

test('the battle marker follows hostility as it changes: allies who fall out fight, and sides at peace do not', () => {
  const armies = [army('guard', 'vellmark', 'keep'), army('spears', 'sorrin', 'keep'), army('host', 'cinderhorde', 'waste'), army('spears2', 'sorrin', 'waste')];
  assert.deepEqual([...battlePlaces(war(armies))], ['waste']);
  assert.deepEqual([...battlePlaces(war(armies, [['crown', 'ashen'], ['crown', 'marches']]))], ['keep']);
});
