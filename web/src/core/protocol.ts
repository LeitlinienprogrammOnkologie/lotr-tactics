// What the page and the core's Web Worker say to each other.
import type { Severity } from '../watch/pacing.ts';
import type { ChronicleEntry, RunSnapshot } from './types.ts';

/**
 * The scenarios the page offers, by their fixtures' names in tests/LotrTactics.Tests/Fixtures/: the three slices, and
 * the invented test world with its three sides.
 */
export const scenarios = ['road-to-rivendell', 'helms-deep', 'rohan-and-the-ents', 'the-ember-war'] as const;
export type ScenarioId = (typeof scenarios)[number];

/** How many days ahead the worker looks, so the page can slow down before a turning point and warn Fate of a roll. */
export const LOOKAHEAD_DAYS = 2;

export type Request =
  | { kind: 'start'; scenario: ScenarioId; seed: string }
  /** Simulates one tick. The page keeps the clock: it asks for the next day when it has shown this one. */
  | { kind: 'step' }
  /** Plays the run on by a day after its ending, as the person asked. */
  | { kind: 'playOn' }
  | { kind: 'place'; anchor: string; shift: number }
  | { kind: 'withdraw'; anchor: string };

/**
 * What the coming days hold, from a copy of the run the worker keeps LOOKAHEAD_DAYS ahead with the same seed and
 * Fate's inputs: which anchors will roll, and in how many steps (1 is the next, which lives the day the run is on), and
 * the strongest event in those days.
 * Whether an anchor will fire is not told: that is Fate's to change.
 */
export interface Ahead {
  rolls: { anchor: string; inDays: number }[];
  severity: Severity;
}

export type Response =
  /** The core is loaded and can start runs. */
  | { kind: 'ready' }
  /**
   * How the run stands now, with the chronicle entries since the last update and what the coming days hold. `started`
   * is set on a run's first update, so the page starts its chronicle afresh.
   */
  | { kind: 'update'; started: boolean; snapshot: RunSnapshot; entries: ChronicleEntry[]; ahead: Ahead }
  /** The map the run is played on, sent when a run starts: the path the core read it from, and its text. */
  | { kind: 'map'; path: string; json: string }
  /** The core rejected a request, or the worker could not load what it needed. */
  | { kind: 'error'; message: string };
