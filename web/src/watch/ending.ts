// How a run is decided and how it ends, for watching, as pure functions (design §10). Its verdict is a turning point with
// a card of its own, and the run plays on past it. Its ending stops the run until the person asks to play on, which the
// page offers. Then it goes on day by day as before, except that nothing ends it again and Fate is closed.
import { sideText } from '../core/sides.ts';
import type { Request } from '../core/protocol.ts';
import type { RunSnapshot } from '../core/types.ts';
import type { Card } from './Cards.tsx';
import { withoutDate, type Beat } from './pacing.ts';

/** The cards of the day that led to `run`, in the order they are shown: the war's verdict, if the day brought it, on its own. */
export function cardsOf(
  run: RunSnapshot,
  day: {
    /** The card for the places the followed company came to, if it came to any. */
    arrival: Card | null;
    beat: Beat;
    /** The anchors Fate is warned of. */
    moment: { anchor: string; inDays: number }[];
    /** Whether the clock stops for the day. */
    paused: boolean;
  },
): Card[] {
  const { arrival, beat, moment, paused } = day;
  const cards: Card[] = arrival === null ? [] : [arrival];
  const decided = beat.entries.find((e) => e.kind === 'verdict');
  const rest = decided === undefined ? beat : { ...beat, entries: beat.entries.filter((e) => e !== decided) };
  if (beat.severity > 0 && (decided === undefined || rest.entries.length > 0 || rest.rolls.length > 0)) {
    cards.push({ kind: 'beat', beat: rest, paused });
  }

  if (decided !== undefined && run.verdict !== undefined) {
    cards.push({ kind: 'verdict', tick: beat.tick, date: beat.date, side: sideText(run, run.verdict.side), text: withoutDate(decided), paused });
  }

  if (moment.length > 0) {
    cards.push({ kind: 'moment', anchors: moment, paused });
  }

  return cards;
}

/** The run's verdict in a sentence, or null while it has none. */
export const verdictText = (run: RunSnapshot): string | null =>
  run.verdict === undefined
    ? null
    : `The war was decided for ${sideText(run, run.verdict.side)}, by ${run.verdict.id} on day ${run.verdict.tick}.`;

type Ending = Pick<RunSnapshot, 'endedBy'>;

/**
 * What the page asks the worker for to live the run's next day: a step until it ends, and a day played on past its ending
 * if the person has asked for that (`playsOn`). Null when they haven't: the run is over.
 */
export const nextRequest = (run: Ending, playsOn: boolean): Extract<Request['kind'], 'step' | 'playOn'> | null =>
  run.endedBy === null ? 'step' : playsOn ? 'playOn' : null;

/** Whether the page offers to play the run on: it has ended, and the person has not taken the offer yet. */
export const offersToPlayOn = (run: Ending, playsOn: boolean): boolean => run.endedBy !== null && !playsOn;

/** The status line: the day and its date, how the run ended if it has, and what the clock is doing. */
export function statusText(run: RunSnapshot, clock: { playing: boolean; stopped: boolean; playsOn: boolean }): string {
  const day = `Day ${run.tick} · ${run.date}`;
  if (offersToPlayOn(run, clock.playsOn)) {
    return `${day} · Ended by ${run.endedBy}.`;
  }

  const ended = run.endedBy === null ? '' : ` · Ended by ${run.endedBy} on day ${run.tick - (run.daysPlayedOn ?? 0)}`;
  const doing = clock.playing ? (run.endedBy === null ? 'playing…' : 'playing on…') : clock.stopped ? 'stopped for a turning point' : 'paused';
  return `${day}${ended} · ${doing}`;
}
