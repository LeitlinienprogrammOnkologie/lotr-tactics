// What the page and the engine's Web Worker say to each other.
import type { ChronicleEntry, RunSnapshot } from './types.ts';

/** The slice scenarios the page offers, by their file names in data/scenarios/. */
export const scenarios = ['road-to-rivendell', 'helms-deep'] as const;
export type ScenarioId = (typeof scenarios)[number];

export type Request =
  | { kind: 'start'; scenario: ScenarioId; seed: string }
  | { kind: 'step' }
  | { kind: 'play' }
  | { kind: 'pause' }
  | { kind: 'place'; anchor: string; shift: number }
  | { kind: 'withdraw'; anchor: string };

export type Response =
  /** The engine is loaded and can start runs. */
  | { kind: 'ready' }
  /**
   * How the run stands now, with the chronicle entries since the last update. `started` is set on a run's first
   * update, so the page starts its chronicle afresh.
   */
  | { kind: 'update'; started: boolean; snapshot: RunSnapshot; entries: ChronicleEntry[]; playing: boolean }
  /** The engine or the core rejected a request, or the worker could not load what it needed. */
  | { kind: 'error'; message: string };
