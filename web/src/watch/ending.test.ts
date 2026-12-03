import assert from 'node:assert/strict';
import { test } from 'node:test';
import type { ChronicleEntry, RunSnapshot } from '../core/types.ts';
import { cardsOf, nextRequest, offersToPlayOn, statusText, verdictText } from './ending.ts';
import { beatOf } from './pacing.ts';

const entry = (kind: string, text = kind): ChronicleEntry => ({ tick: 14, date: '15 Sowing 412', text: `15 Sowing 412: ${text}`, knownTo: [], kind });
const snapshot = (more: Partial<RunSnapshot> = {}): RunSnapshot => ({
  tick: 15,
  date: '16 Sowing 412',
  endedBy: null,
  companies: [],
  armies: [],
  places: [],
  sides: [
    { id: 'crown', name: 'the Crown' },
    { id: 'ashen', name: 'the Ashen Horde' },
  ],
  hostility: [['crown', 'ashen']],
  factions: [],
  characters: [],
  anchors: [],
  fate: { budget: 0, free: 0, spent: 0, refunded: 0, locked: 0 },
  incidents: { spent: [], cooldowns: [], commonsMet: [], delays: [] },
  ...more,
});
const verdict = { id: 'horde-broken', side: 'crown', tick: 14 };

test('the day the war is decided brings a card of its own, after the rest of the day, with the side and the entry', () => {
  const run = snapshot({ verdict });
  const beat = beatOf(run, [entry('placeCaptured'), entry('verdict', 'The war is won.')], '15 Sowing 412');
  const cards = cardsOf(run, { arrival: null, beat, moment: [], paused: true });
  assert.deepEqual(
    cards.map((c) => [c.kind, c.paused]),
    [
      ['beat', true],
      ['verdict', true],
    ],
  );
  const [day, decided] = cards;
  assert.ok(day.kind === 'beat' && decided.kind === 'verdict');
  // The verdict's entry is told once.
  assert.deepEqual(day.beat.entries.map((e) => e.kind), ['placeCaptured']);
  assert.deepEqual(decided, { kind: 'verdict', tick: 14, date: '15 Sowing 412', side: 'the Crown side', text: 'The war is won.', paused: true });
});

test('a day that brings the verdict and nothing else worth showing has its card alone, and later days have none', () => {
  const run = snapshot({ verdict });
  const alone = beatOf(run, [entry('departure'), entry('verdict')], 'd');
  assert.deepEqual(cardsOf(run, { arrival: null, beat: alone, moment: [], paused: false }).map((c) => c.kind), ['verdict']);
  const later = snapshot({ tick: 16, verdict });
  const beat = beatOf(later, [{ ...entry('killed'), tick: 15 }], 'd');
  assert.deepEqual(cardsOf(later, { arrival: null, beat, moment: [{ anchor: 'a', inDays: 1 }], paused: false }).map((c) => c.kind), ['beat', 'moment']);
});

test("the verdict stays told after its day: who the war was decided for, by what and when, or nothing while it isn't", () => {
  assert.equal(verdictText(snapshot()), null);
  assert.equal(verdictText(snapshot({ tick: 18, endedBy: 'crown-wins', verdict })), 'The war was decided for the Crown side, by horde-broken on day 14.');
});

test('a run steps until it ends, stays ended until the person asks, and then plays on', () => {
  const going = snapshot();
  const over = snapshot({ tick: 18, endedBy: 'crown-wins' });
  assert.equal(nextRequest(going, false), 'step');
  assert.equal(nextRequest(over, false), null);
  assert.equal(nextRequest(over, true), 'playOn');
  assert.equal(nextRequest(snapshot({ tick: 21, endedBy: 'crown-wins', daysPlayedOn: 3 }), true), 'playOn');
});

test('the page offers to play on once a run has ended, until the person has taken the offer', () => {
  const over = snapshot({ tick: 18, endedBy: 'undecided' });
  assert.equal(offersToPlayOn(snapshot(), false), false);
  assert.equal(offersToPlayOn(snapshot({ verdict }), false), false);
  assert.equal(offersToPlayOn(over, false), true);
  assert.equal(offersToPlayOn(over, true), false);
});

test('the status says how a run ended, and on which day once it is played on past it', () => {
  const clock = { playing: false, stopped: false, playsOn: false };
  assert.equal(statusText(snapshot(), { ...clock, playing: true }), 'Day 15 · 16 Sowing 412 · playing…');
  assert.equal(statusText(snapshot(), { ...clock, stopped: true }), 'Day 15 · 16 Sowing 412 · stopped for a turning point');
  assert.equal(statusText(snapshot(), clock), 'Day 15 · 16 Sowing 412 · paused');
  const over = snapshot({ tick: 18, date: '19 Sowing 412', endedBy: 'crown-wins' });
  assert.equal(statusText(over, clock), 'Day 18 · 19 Sowing 412 · Ended by crown-wins.');
  const after = { ...over, tick: 20, date: '21 Sowing 412', daysPlayedOn: 2 };
  assert.equal(statusText(after, { ...clock, playing: true, playsOn: true }), 'Day 20 · 21 Sowing 412 · Ended by crown-wins on day 18 · playing on…');
  assert.equal(statusText(after, { ...clock, playsOn: true }), 'Day 20 · 21 Sowing 412 · Ended by crown-wins on day 18 · paused');
});
