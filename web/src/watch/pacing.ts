// How a run is paced for watching, as pure functions. Quiet days of travel pass at the chosen speed; a day with a
// sighting holds longer, a turning point longer still or stops the clock, and days with a foe close at hand slow down.
// The slowest speeds follow the grand-strategy games (about 2 s a day at their slowest), and the default lets the
// road to Rivendell play in about a minute rather than eight seconds.
import type { AnchorSnapshot, ChronicleEntry, RunSnapshot, SideSnapshot } from '../core/types.ts';
import { canEverPlace } from './fate.ts';

/** How long a quiet day lasts at 1×, in milliseconds. */
export const DAY_MS = 1500;

export const speeds = [
  { label: '½×', factor: 0.5 },
  { label: '1×', factor: 1 },
  { label: '2×', factor: 2 },
  { label: '4×', factor: 4 },
  { label: '8×', factor: 8 },
] as const;

/** How much an event matters to someone watching: 0 routine, 1 worth noticing, 2 a turning point. */
export type Severity = 0 | 1 | 2;

/** The feel of an event, which colours it: routine travel, danger, Fate's work, hope, or the war's verdict and the end. */
export type Tone = 'routine' | 'danger' | 'fate' | 'hope' | 'end';

/** Movement: folded away in the chronicle's key events, and never a reason to slow down. */
const travel = new Set(['departure', 'arrival', 'armyDeparture', 'armyArrival']);
const noticed = new Set([
  'sightingAtPlace',
  'sightingOnRoute',
  'armySightingAtPlace',
  'armySightingOnRoute',
  'armyAppears',
  'armyRemoved',
  'armyRetreats',
  'armyLeaderless',
  'boundMoraleLost',
  'battleEnds',
  'lureAttempt',
  'claim',
  'worn',
]);
const turning = new Set([
  'anchor',
  'verdict',
  'ending',
  'encounterAtPlace',
  'encounterOnRoute',
  'subdued',
  'killed',
  'escape',
  'itemTaken',
  'corrupted',
  'gaveUp',
  'restored',
  'battleBegins',
  'siegeBegins',
  'armyDestroyed',
  'armyRouts',
  'killedInBattle',
  'takenInBattle',
  // An item destroyed with a character bound to it, and one back in its maker's hands.
  'boundKilled',
  'returnedToMaker',
  'placeCaptured',
  // The politics: a faction changing side, two sides falling out or making peace, a dominated character going free, and
  // a faction's leader succeeded. A faction joining a side is any kind `joins:<side id>` (isJoining).
  'fallsBackToNeutral',
  'becomeHostile',
  'makePeace',
  'dominationEnds',
  'succession',
]);
const hopeful = new Set(['escape', 'restored', 'dominationEnds', 'makePeace']);

/** Whether an entry of `kind` is a faction joining a side: its side's own template, of the kind `joins:<side id>`. */
const isJoining = (kind: string) => kind.startsWith('joins:');

/** Whether an entry of `kind` is a company or army moving from place to place. */
export const isTravel = (kind: string) => travel.has(kind);

export function severityOf(kind: string): Severity {
  return turning.has(kind) || isJoining(kind) ? 2 : noticed.has(kind) ? 1 : 0;
}

/**
 * The tone of an entry of `kind` in a run with `sides`. The viewer follows the first side declared (travel.ts's
 * defaultFocus), so a faction joining it reads as hope, and joining any other as danger.
 */
export function toneOf(kind: string, sides: readonly SideSnapshot[]): Tone {
  if (kind === 'anchor') {
    return 'fate';
  }

  if (kind === 'ending' || kind === 'verdict') {
    return 'end';
  }

  if (hopeful.has(kind) || (sides.length > 0 && kind === `joins:${sides[0].id}`)) {
    return 'hope';
  }

  return severityOf(kind) > 0 ? 'danger' : 'routine';
}

/** What a day brought: the anchors that rolled on it, its entries worth showing, and how much it matters. */
export interface Beat {
  tick: number;
  date: string;
  severity: Severity;
  rolls: AnchorSnapshot[];
  entries: ChronicleEntry[];
}

/**
 * The day a run lives next, if it does: its tick, or once it has ended, the one after it, since it then stays on the last
 * day it lived: the one it ended on, or the last it was played on to.
 */
export const nextDayOf = (run: Pick<RunSnapshot, 'tick' | 'endedBy'>) => (run.endedBy !== null ? run.tick + 1 : run.tick);

/**
 * The day a step simulated, given the snapshot after it. A step lives one day: its entries and rolls carry that day's
 * tick and date, and then the run moves on to the next day, unless the run has ended.
 */
export const dayOf = (after: RunSnapshot) => nextDayOf(after) - 1;

/** Whether the day that led to `after` is the one the run ended on, and not one it was played on to since. */
const endedThen = (after: RunSnapshot) => after.endedBy !== null && (after.daysPlayedOn ?? 0) === 0;

/**
 * The beat of the day a step simulated, from the snapshot after it, its entries, and `date`, the date of that day (the
 * snapshot before's, which a run that has ended keeps in the one after too): an anchor rolling is a turning point whether
 * or not it fired.
 */
export function beatOf(after: RunSnapshot, entries: readonly ChronicleEntry[], date: string): Beat {
  const tick = dayOf(after);
  const rolls = after.anchors.filter((a) => a.rolledOn === tick);
  const shown = entries.filter((e) => severityOf(e.kind) > 0);
  const severity = Math.max(rolls.length > 0 ? 2 : 0, endedThen(after) ? 2 : 0, ...shown.map((e) => severityOf(e.kind))) as Severity;
  return { tick, date: after.endedBy !== null ? after.date : (entries[0]?.date ?? date), severity, rolls, entries: shown };
}

/**
 * The anchors Fate is to be warned of now, since she can still shift them: those of `rolls`, the coming ones, that roll
 * with the next step, unless she was `warned` already. Where the odds price her points, that's hinges alone. None once the
 * run has ended, since she is closed then.
 */
export function momentOf<Roll extends { anchor: string; inDays: number }>(
  run: Pick<RunSnapshot, 'endedBy' | 'anchors' | 'fate'>,
  rolls: readonly Roll[],
  warned: ReadonlySet<string>,
): Roll[] {
  const closed = new Set(run.anchors.filter((a) => !canEverPlace(a, run.fate)).map((a) => a.id));
  return run.endedBy !== null ? [] : rolls.filter((r) => r.inDays === 1 && !warned.has(r.anchor) && !closed.has(r.anchor));
}

/** The entries a card has room for: the strongest first, as many as `room`, and how many more there are. */
export function strongest(entries: readonly ChronicleEntry[], room: number): { shown: ChronicleEntry[]; more: number } {
  const ranked = entries
    .map((entry, i) => ({ entry, i }))
    .sort((a, b) => severityOf(b.entry.kind) - severityOf(a.entry.kind) || a.i - b.i)
    .slice(0, room)
    .sort((a, b) => a.i - b.i)
    .map((r) => r.entry);
  return { shown: ranked, more: Math.max(0, entries.length - room) };
}

/**
 * Whether the clock should stop for a day, when stopping at turning points: the day before an anchor rolls, so Fate
 * can still shift it, and a day with a turning point other than an anchor's roll Fate was warned of. The roll itself
 * only holds the day longer, since there is nothing left to do about it.
 */
export function stopsFor(beat: Beat, moment: readonly unknown[], warned: ReadonlySet<string>): boolean {
  return (
    moment.length > 0 ||
    beat.rolls.some((a) => !warned.has(a.id)) ||
    beat.entries.some((e) => severityOf(e.kind) === 2 && e.kind !== 'anchor')
  );
}

/** How close a foe has to be, in travel days, for the clock to slow down. */
export const CLOSE_DAYS = 2;

/**
 * How long to hold on a day before the next, at the speed `factor`: a quiet day DAY_MS / factor, one worth noticing
 * nearly twice that and a turning point three times, so there is time to read it, and a third longer again while a
 * foe is within CLOSE_DAYS, or the coming days hold a turning point.
 */
export function holdMs(severity: Severity, factor: number, foeDays: number | null, aheadSeverity: Severity = 0): number {
  const base = DAY_MS / factor;
  const beat = severity === 2 ? 3 : severity === 1 ? 1.8 : 1;
  const tense = (foeDays !== null && foeDays <= CLOSE_DAYS) || aheadSeverity === 2 ? 1.35 : 1;
  return Math.round(base * beat * tense);
}

/** How long tokens take to glide to where a day puts them: the quiet part of the day, so they keep moving between days. */
export const glideMs = (factor: number) => Math.round(DAY_MS / factor);

/** The text of an entry without the date it starts with: the chronicle shows the date once for the whole day. */
export function withoutDate(entry: ChronicleEntry): string {
  const prefix = `${entry.date}: `;
  return entry.text.startsWith(prefix) ? entry.text.slice(prefix.length) : entry.text;
}
