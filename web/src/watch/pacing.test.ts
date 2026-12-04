import assert from 'node:assert/strict';
import { test } from 'node:test';
import type { AnchorSnapshot, ChronicleEntry, RunSnapshot, SideSnapshot } from '../core/types.ts';
import { beatOf, DAY_MS, dayOf, holdMs, isTravel, momentOf, nextDayOf, severityOf, stopsFor, strongest, toneOf, withoutDate } from './pacing.ts';

const entry = (kind: string, text = 'x'): ChronicleEntry => ({ tick: 4, date: '27 September 3018', text, knownTo: [], kind });
const anchor = (id: string, rolledOn: number | null, fired = false): AnchorSnapshot => ({
  id,
  name: id,
  rolledOn,
  fired,
  probability: 0.5,
  placements: [],
});
const snapshot = (anchors: AnchorSnapshot[], endedBy: string | null = null): RunSnapshot => ({
  tick: 4,
  date: '27 September 3018',
  endedBy,
  companies: [],
  armies: [],
  places: [],
  sides: [],
  hostility: [],
  factions: [],
  characters: [],
  anchors,
  fate: { budget: 0, free: 0, spent: 0, refunded: 0, locked: 0 },
  incidents: { spent: [], cooldowns: [], commonsMet: [], delays: [] },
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

test('travel is routine, a sighting worth noticing, and anchors, encounters and deaths are turning points', () => {
  assert.equal(severityOf('departure'), 0);
  assert.ok(isTravel('arrival') && isTravel('armyDeparture') && !isTravel('sightingAtPlace'));
  assert.equal(severityOf('sightingOnRoute'), 1);
  assert.equal(severityOf('anchor'), 2);
  assert.equal(severityOf('killed'), 2);
  assert.equal(severityOf('some-kind-a-later-core-adds'), 0);
  assert.deepEqual(
    ['anchor', 'ending', 'escape', 'killed', 'arrival'].map((kind) => toneOf(kind, goodAndEvil)),
    ['fate', 'end', 'hope', 'danger', 'routine'],
  );
});

test('a death with a destroyed item and an item back with its maker are turning points, and an army shaken with it worth noticing', () => {
  const items = ['boundKilled', 'returnedToMaker', 'boundMoraleLost'];
  assert.deepEqual(items.map(severityOf), [2, 2, 1]);
  assert.deepEqual(items.map((kind) => toneOf(kind, goodAndEvil)), ['danger', 'danger', 'danger']);
});

test('a change of side, a domination ending and a succession are turning points, coloured by what they mean', () => {
  const politics = ['joins:good', 'joins:evil', 'fallsBackToNeutral', 'dominationEnds', 'succession'];
  assert.deepEqual(politics.map(severityOf), [2, 2, 2, 2, 2]);
  assert.deepEqual(politics.map((kind) => toneOf(kind, goodAndEvil)), ['hope', 'danger', 'danger', 'hope', 'danger']);
  assert.ok(politics.every((kind) => !isTravel(kind)));
});

test('joining the first side declared reads as hope and joining any other as danger, whatever the sides are called', () => {
  assert.deepEqual(['joins:crown', 'joins:marches', 'joins:ashen'].map((kind) => toneOf(kind, threeSides)), ['hope', 'danger', 'danger']);
  assert.equal(toneOf('joins:good', [...goodAndEvil].reverse()), 'danger');
  assert.equal(toneOf('joins:evil', [...goodAndEvil].reverse()), 'hope');
});

test('a change of hostility is a turning point: sides falling out read as danger, and making peace as hope', () => {
  assert.deepEqual(['becomeHostile', 'makePeace'].map(severityOf), [2, 2]);
  assert.deepEqual(['becomeHostile', 'makePeace'].map((kind) => toneOf(kind, threeSides)), ['danger', 'hope']);
  const bargain = beatOf(snapshot([anchor('bargain', 3, true)]), [entry('anchor'), entry('becomeHostile'), entry('makePeace')], 'd3');
  assert.equal(beatOf(snapshot([]), [entry('departure'), entry('becomeHostile')], 'd3').severity, 2);
  assert.equal(stopsFor(bargain, [], new Set(['bargain'])), true);
  assert.deepEqual(strongest(bargain.entries, 3).shown.map((e) => e.kind), ['anchor', 'becomeHostile', 'makePeace']);
});

test("the verdict is a turning point: the clock slows and stops for it, and it reads as the ending does", () => {
  assert.equal(severityOf('verdict'), 2);
  assert.equal(toneOf('verdict', threeSides), 'end');
  const decided = beatOf(snapshot([]), [entry('departure'), entry('verdict')], 'd3');
  assert.equal(decided.severity, 2);
  assert.equal(stopsFor(decided, [], new Set()), true);
});

test("where Fate's points go only on hinges, she is warned of those alone, and the clock stops for the others once they roll", () => {
  const odds = { perPoint: 2, limit: 4, earlyDays: 30, earlyFactor: 1.5, withdrawalReturns: 0.5 };
  const anchors = [{ ...anchor('beds', null), hinge: true }, anchor('raid', null)];
  const coming = [{ anchor: 'raid', inDays: 1 }, { anchor: 'beds', inDays: 1 }];
  const percentages = snapshot(anchors);
  const whole = { ...percentages, fate: { ...percentages.fate, odds } };
  assert.deepEqual(momentOf(percentages, coming, new Set()).map((r) => r.anchor), ['raid', 'beds']);
  assert.deepEqual(momentOf(whole, coming, new Set()).map((r) => r.anchor), ['beds']);

  const warned = new Set(['beds']);
  assert.equal(stopsFor(beatOf(snapshot([anchor('beds', 3)]), [], 'd3'), [], warned), false);
  assert.equal(stopsFor(beatOf(snapshot([anchor('raid', 3)]), [], 'd3'), [], warned), true);
});

test('a day played on past the ending is a day like any other, but for Fate, who is closed', () => {
  // The snapshot after a day played on keeps that day as its tick: the run is on no later day until it is played on again.
  const after = { ...snapshot([anchor('ford', 4, true), anchor('weathertop', 2, true)], 'reached'), daysPlayedOn: 2 };
  assert.equal(dayOf(after), 4);
  assert.equal(nextDayOf(after), 5);
  assert.equal(nextDayOf(snapshot([])), 4);
  const quiet = beatOf({ ...after, anchors: [] }, [entry('departure')], 'the day before');
  assert.deepEqual([quiet.severity, quiet.tick], [0, 4]);
  // Its date is the snapshot's own, even when it brought no entry.
  assert.equal(beatOf({ ...after, anchors: [] }, [], 'the day before').date, '27 September 3018');
  const roll = beatOf(after, [entry('anchor')], 'the day before');
  assert.deepEqual([roll.severity, roll.rolls.map((a) => a.id)], [2, ['ford']]);
  const coming = [{ anchor: 'ford', inDays: 1 }, { anchor: 'shire', inDays: 2 }, { anchor: 'bree', inDays: 1 }];
  assert.deepEqual(momentOf(snapshot([]), coming, new Set(['bree'])).map((r) => r.anchor), ['ford']);
  assert.deepEqual(momentOf(after, coming, new Set()), []);
});

test('the clock slows and stops for a change of side, a domination ending and a succession as for other turning points', () => {
  for (const kind of ['joins:good', 'joins:evil', 'joins:third', 'fallsBackToNeutral', 'dominationEnds', 'succession']) {
    const beat = beatOf(snapshot([]), [entry('departure'), entry(kind)], 'd3');
    assert.equal(beat.severity, 2, kind);
    assert.deepEqual(beat.entries.map((e) => e.kind), [kind]);
    assert.equal(stopsFor(beat, [], new Set()), true, kind);
    assert.equal(holdMs(beat.severity, 1, null), holdMs(2, 1, null));
  }

  // A change of side an anchor brings comes with the anchor's entry: the clock stops for it even when Fate was warned
  // of the roll, as it does for a death the anchor brings.
  const shifted = beatOf(snapshot([anchor('entmoot', 3, true)]), [entry('anchor'), entry('joins:good')], 'd3');
  assert.equal(stopsFor(shifted, [], new Set(['entmoot'])), true);
  assert.deepEqual(strongest(shifted.entries, 3).shown.map((e) => e.kind), ['anchor', 'joins:good']);
});

test("a day's beat is its strongest event, and an anchor that rolled that day is a turning point even if it missed", () => {
  // The snapshot after the step that lived day 3: it is day 4 now.
  assert.equal(beatOf(snapshot([]), [entry('departure'), entry('arrival')], 'd3').severity, 0);
  const sighted = beatOf(snapshot([]), [entry('departure'), entry('sightingAtPlace')], 'd3');
  assert.equal(sighted.severity, 1);
  assert.deepEqual(sighted.entries.map((e) => e.kind), ['sightingAtPlace']);
  const missed = beatOf(snapshot([anchor('weathertop', 3), anchor('ford', null), anchor('shire', 2, true)]), [], 'd3');
  assert.equal(missed.severity, 2);
  assert.deepEqual([missed.tick, missed.date], [3, 'd3']);
  assert.deepEqual(missed.rolls.map((a) => a.id), ['weathertop']);
  // The step a run ends on lives no new day.
  const end = beatOf(snapshot([anchor('ford', 4, true)], 'reached'), [], 'd4');
  assert.equal(end.severity, 2);
  assert.deepEqual(end.rolls.map((a) => a.id), ['ford']);
  assert.equal(dayOf(snapshot([], 'reached')), 4);
});

test('a day holds longer the more it matters, the closer a foe is, and the faster the speed the shorter', () => {
  assert.equal(holdMs(0, 1, null), DAY_MS);
  assert.equal(holdMs(0, 4, null), DAY_MS / 4);
  assert.ok(holdMs(1, 1, null) > holdMs(0, 1, null));
  assert.ok(holdMs(2, 1, null) > holdMs(1, 1, null));
  assert.ok(holdMs(0, 1, 1) > holdMs(0, 1, 5));
  assert.ok(holdMs(0, 1, null, 2) > holdMs(0, 1, null, 1));
});

test('the chronicle drops the date an entry starts with, since it shows it once for the day', () => {
  assert.equal(withoutDate(entry('arrival', '27 September 3018: The walkers arrive.')), 'The walkers arrive.');
  assert.equal(withoutDate(entry('arrival', 'No date here.')), 'No date here.');
});

test('the clock stops the day before an anchor rolls and at turning points, but not again for a roll it warned of', () => {
  const warned = new Set(['weathertop']);
  const roll = beatOf(snapshot([anchor('weathertop', 3, true)]), [entry('anchor')], 'd3');
  assert.equal(stopsFor(roll, [], warned), false);
  assert.equal(stopsFor(roll, [], new Set()), true);
  assert.equal(stopsFor(beatOf(snapshot([]), [entry('sightingAtPlace')], 'd3'), [], warned), false);
  assert.equal(stopsFor(beatOf(snapshot([]), [entry('sightingAtPlace')], 'd3'), [{ anchor: 'ford', inDays: 1 }], warned), true);
  assert.equal(stopsFor(beatOf(snapshot([]), [entry('killed')], 'd3'), [], warned), true);
});

test('a card shows the strongest entries of a day, in the order they happened', () => {
  const day = [entry('sightingAtPlace', 's1'), entry('killed', 'k'), entry('sightingOnRoute', 's2'), entry('anchor', 'a')];
  const { shown, more } = strongest(day, 3);
  assert.deepEqual(shown.map((e) => e.text), ['s1', 'k', 'a']);
  assert.equal(more, 1);
});
