import assert from 'node:assert/strict';
import { test } from 'node:test';
import type { CharacterSnapshot, FactionSnapshot, RunSnapshot, SideSnapshot } from '../core/types.ts';
import { sideText } from '../core/sides.ts';
import { barPosition, crowded, factionGroups, leaderNote, leaderText, leaningOf, marks, sideMarks, signed, theSide, zoneOf } from './factions.ts';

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
const snapshot = (characters: CharacterSnapshot[], sides: SideSnapshot[] = [], hostility: [string, string][] = []): RunSnapshot => ({
  tick: 0,
  date: '23 September 3018',
  endedBy: null,
  companies: [],
  armies: [],
  places: [],
  sides,
  hostility,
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
    ['first', 'first', 'firstGap', 'firstGap', 'neutral', 'neutral', 'neutral', 'secondGap', 'secondGap', 'second', 'second'],
  );
});

const goodAndEvil: SideSnapshot[] = [
  { id: 'good', name: 'good' },
  { id: 'evil', name: 'evil' },
];
const threeSides: SideSnapshot[] = [
  { id: 'crown', name: 'the Crown' },
  { id: 'marches', name: 'the Marches' },
  { id: 'ashen', name: 'the Ashen Horde' },
];

test('a disposition is written with its sign, and a side by its name as the chronicle names it', () => {
  assert.deepEqual([80, 0, -20].map(signed), ['+80', '0', '−20']);
  const slice = snapshot([], goodAndEvil);
  assert.deepEqual(['good', 'evil', 'neutral'].map((side) => sideText(slice, side)), ['good side', 'evil side', 'neutral']);
  assert.equal(sideText(snapshot([], threeSides), 'ashen'), 'the Ashen Horde side');
  assert.deepEqual([goodAndEvil[0], threeSides[0]].map(theSide), ['the good side', 'the Crown side']);
});

const leaning = (side: string, dispositions: [string, number][]): FactionSnapshot => ({
  id: 'woodfolk',
  name: 'The woodfolk',
  side,
  disposition: dispositions[0]?.[1] ?? 0,
  dispositions: dispositions.map(([s, disposition]) => ({ side: s, disposition })),
  leader: null,
});

test('with two sides hostile to each other, a faction leans along one bar from the second side to the first', () => {
  const slice = snapshot([], goodAndEvil, [['evil', 'good']]);
  assert.deepEqual(leaningOf(leaning('neutral', [['good', 42], ['evil', -42]]), slice), {
    kind: 'between',
    first: goodAndEvil[0],
    second: goodAndEvil[1],
    disposition: 42,
  });
});

test('with more sides, a faction leans toward each side on a bar of its own, in the order the sides are declared', () => {
  const war = snapshot([], threeSides, [['crown', 'ashen'], ['marches', 'ashen']]);
  assert.deepEqual(leaningOf(leaning('crown', [['crown', 60], ['marches', 48], ['ashen', -38]]), war), {
    kind: 'perSide',
    bars: [
      { side: threeSides[0], disposition: 60, on: true },
      { side: threeSides[1], disposition: 48, on: false },
      { side: threeSides[2], disposition: -38, on: false },
    ],
  });
  // A side missing from the dispositions is at 0.
  assert.deepEqual(leaningOf(leaning('neutral', [['crown', 20]]), war), {
    kind: 'perSide',
    bars: [
      { side: threeSides[0], disposition: 20, on: false },
      { side: threeSides[1], disposition: 0, on: false },
      { side: threeSides[2], disposition: 0, on: false },
    ],
  });
});

test('two sides hostile to each other lean on a bar each once a move in a peace between them has pulled the two numbers apart', () => {
  const warAgain = snapshot([], goodAndEvil, [['good', 'evil']]);
  assert.equal(leaningOf(leaning('neutral', [['good', 40], ['evil', 30]]), warAgain).kind, 'perSide');
  assert.equal(leaningOf(leaning('neutral', [['good', 0], ['evil', 0]]), warAgain).kind, 'between');
});

test('two sides at peace with each other lean on a bar each, as more sides do', () => {
  const atPeace = snapshot([], goodAndEvil, []);
  const leant = leaningOf(leaning('good', [['good', 70], ['evil', -70]]), atPeace);
  assert.equal(leant.kind, 'perSide');
});

test("a side's own bar is marked where a faction joins it, at +60, and where one on it falls back to neutral, inside +30", () => {
  assert.deepEqual(
    sideMarks.map((m) => [m.disposition, m.at, m.joins]),
    [
      [30, 0.65, false],
      [60, 0.8, true],
    ],
  );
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

const realm = (id: string, side: string, leader: string | null = null): FactionSnapshot => ({ id, name: `The ${id}`, side, disposition: 0, dispositions: [], leader });

test('a run of more factions than the panel holds whole shows each on a line, grouped by the side it is on in the order the sides are declared, the neutral last', () => {
  const run = (factions: FactionSnapshot[]): RunSnapshot => ({ ...snapshot([], goodAndEvil, [['good', 'evil']]), factions });
  const few = ['a', 'b', 'c', 'd', 'e', 'f', 'g', 'h'].map((id) => realm(id, 'good'));
  assert.equal(crowded(run(few)), false);

  const many = run([realm('shire', 'good'), realm('bree', 'neutral'), realm('mordor', 'evil'), realm('rohan', 'good'), realm('dunland', 'evil'), ...few.slice(0, 4), realm('woses', 'neutral')]);
  assert.equal(crowded(many), true);
  assert.deepEqual(
    factionGroups(many).map((group) => [group.side?.id ?? 'neutral', group.factions.map((f) => f.id)]),
    [
      ['good', ['shire', 'rohan', 'a', 'b', 'c', 'd']],
      ['evil', ['mordor', 'dunland']],
      ['neutral', ['bree', 'woses']],
    ],
  );
  // A side no faction is on has no group.
  assert.deepEqual(factionGroups(run(few)).map((group) => group.side?.id ?? 'neutral'), ['good']);
});

test("on a faction's line, its leader is told only when they are not active, since that pulls the faction", () => {
  const run = snapshot([character('king', 'The king', 'subdued', 'counsellor'), character('counsellor', 'The counsellor'), character('heir', 'The heir')]);
  assert.equal(leaderNote(realm('rohan', 'good', 'heir'), run), null);
  assert.equal(leaderNote(realm('rohan', 'good', null), run), null);
  assert.equal(leaderNote(realm('rohan', 'good', 'king'), run), 'Led by The king, dominated by The counsellor');
});
