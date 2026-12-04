import assert from 'node:assert/strict';
import { test } from 'node:test';
import type { ArmySnapshot, CharacterSnapshot, PositionSnapshot, RunSnapshot } from '../core/types.ts';
import type { Point } from './geometry.ts';
import type { MapData } from './mapData.ts';
import { daysBetween, daysText, defaultFocus, followed, nearestFoe, pathBetween, placesPassed, pointOf, sideOfCompany, type Focus } from './travel.ts';

// a --2 days-- b --4 days-- c, in a straight line east, 10 m a day; and d, 1 day north of b.
const map: MapData = {
  name: 'test',
  regions: [],
  places: [
    { id: 'a', name: 'A', description: null, region: null, edge: false, at: [0, 0] },
    { id: 'b', name: 'B', description: null, region: null, edge: false, at: [20, 0] },
    { id: 'c', name: 'C', description: null, region: null, edge: false, at: [60, 0] },
    { id: 'd', name: 'D', description: null, region: null, edge: false, at: [20, 10] },
  ],
  routes: [
    { id: 'ab', between: ['a', 'b'], line: [[0, 0], [20, 0]], terrain: 'road', travelDays: 2 },
    { id: 'bc', between: ['b', 'c'], line: [[20, 0], [60, 0]], terrain: 'road', travelDays: 4 },
    { id: 'db', between: ['d', 'b'], line: [[20, 10], [20, 0]], terrain: 'road', travelDays: 1 },
  ],
  rivers: [],
  geographic: true,
};

const at = (place: string): PositionSnapshot => ({ kind: 'atPlace', place });
const on = (route: string, from: string, to: string, daysTravelled: number, routeDays: number): PositionSnapshot => ({
  kind: 'onRoute',
  route,
  from,
  to,
  daysTravelled,
  routeDays,
});
const company = (id: string): Focus => ({ kind: 'company', id });
const army = (id: string): Focus => ({ kind: 'army', id });
const same = (actual: readonly Point[] | null, expected: Point[]) =>
  assert.deepEqual(actual?.map(([x, y]) => [Math.round(x * 1e6) / 1e6, Math.round(y * 1e6) / 1e6]), expected);

test('a token on a route stands its share of the travel days along the line, from the place it set out from', () => {
  assert.deepEqual(pointOf(on('bc', 'b', 'c', 1, 4), map), { at: [30, 0], place: null });
  assert.deepEqual(pointOf(on('bc', 'c', 'b', 1, 4), map), { at: [50, 0], place: null });
  assert.deepEqual(pointOf(at('b'), map), { at: [20, 0], place: 'b' });
  assert.equal(pointOf(at('nowhere'), map), null);
});

test('the way a token went in a day follows its routes through the places it passed', () => {
  same(pathBetween(on('bc', 'b', 'c', 1, 4), on('bc', 'b', 'c', 2, 4), map), [[30, 0], [40, 0]]);
  // From a route, through the place at its end, onto the next.
  same(pathBetween(on('ab', 'a', 'b', 1, 2), on('bc', 'b', 'c', 1, 4), map), [[10, 0], [20, 0], [20, 0], [30, 0]]);
  // Across a whole route between two places, the wrong way round of its line.
  same(pathBetween(at('b'), at('d'), map), [[20, 0], [20, 0], [20, 10]]);
  // Nothing joins a and d directly: a straight line.
  same(pathBetween(at('a'), at('d'), map), [[0, 0], [20, 10]]);
});

test('the travel days between two positions go the shortest way along the routes', () => {
  assert.equal(daysBetween(at('a'), at('c'), map), 6);
  assert.equal(daysBetween(at('d'), at('c'), map), 5);
  assert.equal(daysBetween(on('ab', 'a', 'b', 0.5, 2), on('bc', 'b', 'c', 1, 4), map), 2.5);
  // On the same route, coming towards each other.
  assert.equal(daysBetween(on('bc', 'b', 'c', 1, 4), on('bc', 'c', 'b', 1, 4), map), 2);
});

/** A character as the core's snapshot gives them: in a faction or none, and on `side`, their faction's or their own. */
const character = (id: string, faction: string | null, side: string, state: CharacterSnapshot['state'] = 'active'): CharacterSnapshot => ({
  id,
  name: id,
  faction,
  side,
  state,
  dominatedBy: null,
  will: 50,
  hope: 50,
  ratings: { prowess: 5, stealth: 5, perception: 5, leadership: 5, persuasion: 5 },
  items: [],
});

const snapshot = (): RunSnapshot => ({
  tick: 3,
  date: '',
  endedBy: null,
  companies: [
    { id: 'walkers', name: 'The walkers', members: ['w1', 'w2'], position: at('a') },
    { id: 'guide', name: 'The guide', members: ['g'], position: at('c') },
    { id: 'near', name: 'The near hunters', members: ['h1'], position: on('ab', 'b', 'a', 1, 2) },
    { id: 'far', name: 'The far hunters', members: ['h2'], position: at('d') },
  ],
  armies: [],
  places: [],
  sides: [
    { id: 'good', name: 'good' },
    { id: 'evil', name: 'evil' },
  ],
  hostility: [['good', 'evil']],
  factions: [
    { id: 'free', name: 'Free', side: 'good', dispositions: [], leader: null },
    { id: 'dark', name: 'Dark', side: 'evil', dispositions: [], leader: null },
  ],
  characters: [
    character('w1', 'free', 'good'),
    character('w2', 'free', 'good'),
    character('g', 'free', 'good'),
    character('h1', 'dark', 'evil'),
    character('h2', 'dark', 'evil'),
  ],
  anchors: [],
  fate: { budget: 0, free: 0, spent: 0, refunded: 0, locked: 0 },
  incidents: { spent: [], cooldowns: [], commonsMet: [], delays: [] },
});

test('the nearest foe is the closest company of the other side by travel days', () => {
  const run = snapshot();
  const foe = nearestFoe(company('walkers'), run, map);
  assert.equal(foe?.id, 'near');
  assert.equal(foe?.days, 1);
  assert.equal(nearestFoe(company('near'), run, map)?.id, 'walkers');
});

/** `run` with the faction `id` on `side`, and its members with it, as the core's snapshot gives a member their faction's side. */
const withSide = (run: RunSnapshot, id: string, side: string): RunSnapshot => ({
  ...run,
  factions: run.factions.map((f) => (f.id === id ? { ...f, side } : f)),
  characters: run.characters.map((c) => (c.faction === id ? { ...c, side } : c)),
});

test("a company's side and its foes follow its faction's side as it changes during the run", () => {
  const run = snapshot();
  const fallenBack = withSide(run, 'dark', 'neutral');
  assert.equal(sideOfCompany(fallenBack.companies[2], fallenBack), 'neutral');
  assert.equal(nearestFoe(company('walkers'), fallenBack, map), null);
  const turned = withSide(run, 'free', 'evil');
  assert.equal(sideOfCompany(turned.companies[0], turned), 'evil');
  assert.equal(nearestFoe(company('near'), turned, map), null);
});

test('a company whose first member who acts is in no faction is on that character\'s own side, as the snapshot gives it', () => {
  // The guide is in no faction, on the good side of their own, as a wizard who serves no people is; then turned to evil.
  const run = snapshot();
  const wandering = { ...run, characters: run.characters.map((c) => (c.id === 'g' ? { ...c, faction: null } : c)) };
  assert.equal(sideOfCompany(wandering.companies[1], wandering), 'good');
  assert.equal(nearestFoe(company('guide'), wandering, map)?.id, 'near');
  const turned = { ...wandering, characters: wandering.characters.map((c) => (c.id === 'g' ? { ...c, side: 'evil', state: 'corrupted' as const } : c)) };
  assert.equal(sideOfCompany(turned.companies[1], turned), 'evil');
  assert.equal(nearestFoe(company('guide'), turned, map)?.id, 'walkers');
});

test('the viewer follows the biggest company on the first side declared', () => {
  assert.deepEqual(defaultFocus(snapshot()), company('walkers'));
  // The same run with the sides declared the other way round: the hunters' side comes first.
  const run = snapshot();
  const reversed = { ...run, sides: [...run.sides].reverse() };
  assert.deepEqual(defaultFocus(reversed), company('near'));
});

/** The walkers' realm and the guide's allies, and a horde hostile to both: the hunters. */
const threeSides = (hostility: [string, string][]): RunSnapshot => {
  const run = snapshot();
  return {
    ...run,
    sides: [
      { id: 'crown', name: 'the Crown' },
      { id: 'marches', name: 'the Marches' },
      { id: 'ashen', name: 'the Ashen Horde' },
    ],
    hostility,
    factions: [
      { id: 'free', name: 'Free', side: 'crown', dispositions: [], leader: null },
      { id: 'allies', name: 'Allies', side: 'marches', dispositions: [], leader: null },
      { id: 'dark', name: 'Dark', side: 'ashen', dispositions: [], leader: null },
    ],
    characters: run.characters.map((c) =>
      c.id === 'g' ? { ...c, faction: 'allies', side: 'marches' } : { ...c, side: c.faction === 'free' ? 'crown' : 'ashen' },
    ),
  };
};

test('a foe is a company or army of a side hostile to the company, and an ally is none, until they fall out', () => {
  const allied = threeSides([
    ['crown', 'ashen'],
    ['marches', 'ashen'],
  ]);
  assert.equal(nearestFoe(company('walkers'), allied, map)?.id, 'near');
  assert.equal(nearestFoe(company('guide'), allied, map)?.id, 'near');
  // The guide's allies make peace with the horde and fall out with the walkers' realm.
  const fallenOut = threeSides([
    ['crown', 'ashen'],
    ['crown', 'marches'],
  ]);
  assert.equal(nearestFoe(company('guide'), fallenOut, map)?.id, 'walkers');
  assert.equal(nearestFoe(company('near'), fallenOut, map)?.id, 'walkers');
});

const host = (id: string, faction: string, position: PositionSnapshot): ArmySnapshot => ({
  id,
  name: `The ${id}`,
  faction,
  strength: 1000,
  morale: 80,
  leader: null,
  position,
});

test("an army is followed as a company is: its foe is the nearest company or army of a side hostile to its faction's", () => {
  // The dark host stands at d, where the far hunters were: the walkers are 3 days off by b, the guide 5, and the free host,
  // halfway from b to d, half a day.
  const run = {
    ...snapshot(),
    companies: snapshot().companies.filter((c) => c.id !== 'far'),
    armies: [host('dark-host', 'dark', at('d')), host('free-host', 'free', on('db', 'b', 'd', 0.5, 1))],
  };
  assert.deepEqual(nearestFoe(army('dark-host'), run, map), { kind: 'army', id: 'free-host', name: 'The free-host', days: 0.5, position: on('db', 'b', 'd', 0.5, 1) });
  // The free host's foe is the dark host, as the near hunters, on their way from b to a, are 1.5 days off.
  assert.deepEqual(nearestFoe(army('free-host'), run, map), { kind: 'army', id: 'dark-host', name: 'The dark-host', days: 0.5, position: at('d') });
  // Without the free host, the dark host's foe is the walkers.
  const alone = { ...run, armies: [run.armies[0]] };
  assert.deepEqual(nearestFoe(army('dark-host'), alone, map), { kind: 'company', id: 'walkers', name: 'The walkers', days: 3, position: at('a') });
  // And a company's foe may be an army.
  const closer = { ...run, armies: [host('dark-host', 'dark', on('ab', 'a', 'b', 0.5, 2))] };
  assert.equal(nearestFoe(company('walkers'), closer, map)?.id, 'dark-host');
});

test('what the viewer follows is found by its kind, with its snapshot, and is gone once an army is lost to the war or a company has no one left', () => {
  const run = { ...snapshot(), armies: [host('dark-host', 'dark', at('d'))] };
  const guide = run.companies.find((c) => c.id === 'guide');
  assert.deepEqual(followed(army('dark-host'), run), {
    kind: 'army',
    id: 'dark-host',
    name: 'The dark-host',
    position: at('d'),
    side: 'evil',
    army: run.armies[0],
  });
  assert.deepEqual(followed(company('guide'), run), { kind: 'company', id: 'guide', name: 'The guide', position: at('c'), side: 'good', company: guide });
  // An army and a company may share an id: the kind tells them apart.
  assert.equal(followed(army('guide'), run), null);
  assert.equal(followed(army('lost'), run), null);
  const emptied = { ...run, companies: run.companies.map((c) => (c.id === 'guide' ? { ...c, members: [] } : c)) };
  assert.equal(followed(company('guide'), emptied), null);
  assert.equal(followed(null, run), null);
});

test('travel days read to the half day, singular for one', () => {
  assert.deepEqual([daysText(0.2), daysText(1), daysText(1.24), daysText(2.5), daysText(0.1, 'nearly there')], [
    'upon them',
    '1 day',
    '1 day',
    '2.5 days',
    'nearly there',
  ]);
});

test('the places a token came to in a day include one it reached and left again, but not the one it set out from', () => {
  assert.deepEqual(placesPassed(on('ab', 'a', 'b', 1, 2), on('bc', 'b', 'c', 1, 4), map), ['b']);
  assert.deepEqual(placesPassed(at('b'), at('d'), map), ['d']);
  assert.deepEqual(placesPassed(at('a'), on('ab', 'a', 'b', 1, 2), map), []);
  assert.deepEqual(placesPassed(on('bc', 'b', 'c', 1, 4), on('bc', 'b', 'c', 2, 4), map), []);
  assert.deepEqual(placesPassed(at('a'), at('d'), map), ['d']);
});
