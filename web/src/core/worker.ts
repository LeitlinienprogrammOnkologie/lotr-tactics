// The core's Web Worker (ADR-0004): it loads the core in WebAssembly and runs the run, so however long a tick takes,
// the page never waits on one. The page keeps the clock and asks for one tick at a time, so its requests to place or
// withdraw come in between ticks and take effect on the next one.
//
// Beside the run, the worker keeps a lookahead: a second run of the same scenario and seed, given the same placements
// and withdrawals on the same ticks, kept LOOKAHEAD_DAYS ahead. A run is a pure function of those (ADR-0004), so the
// lookahead is what the run will do unless Fate changes something, and when Fate does, the lookahead is played again
// from the start. The page learns from it only which anchors are about to roll and how much the coming days matter.
import { loadCore, type Core, type CoreRun, type ScenarioFiles } from './core.ts';
import { LOOKAHEAD_DAYS, type Ahead, type Request, type Response } from './protocol.ts';
import { severityOf, type Severity } from '../watch/pacing.ts';

const origin = self.location.origin;
const core = loadCore(new URL('/_framework/dotnet.js', origin).href);

interface Started {
  scenario: string;
  files: ScenarioFiles;
  seed: string;
}

/** A placement or withdrawal Fate made, and the tick it was made on, for the lookahead to make again. */
interface Input {
  tick: number;
  anchor: string;
  shift: number | null;
}

let run: CoreRun | null = null;
let tick = 0;
let seen = 0;
let started: Started | null = null;
let inputs: Input[] = [];

/** The lookahead, or null when it could not be played and the page goes without it. */
let lookahead: { run: CoreRun; tick: number; ended: boolean; seen: number; severity: Map<number, Severity> } | null = null;

const post = (response: Response) => self.postMessage(response);

async function read(path: string): Promise<string> {
  const response = await fetch(new URL(path, origin));
  if (!response.ok) {
    throw new Error(`Could not read ${path}: ${response.status} ${response.statusText}. Did \`npm run core\` copy the data?`);
  }

  return response.text();
}

function apply(target: CoreRun, input: Input) {
  if (input.shift === null) {
    target.withdraw(input.anchor);
  } else {
    target.place(input.anchor, input.shift);
  }
}

/** Plays the lookahead again from the start, as far as LOOKAHEAD_DAYS past the run. */
function replayLookahead(loaded: Core) {
  lookahead?.run.end();
  lookahead = null;
  if (started === null) {
    return;
  }

  try {
    lookahead = { run: loaded.start(started.scenario, started.files, started.seed), tick: 0, ended: false, seen: 0, severity: new Map() };
    advanceLookahead();
  } catch {
    lookahead?.run.end();
    lookahead = null;
  }
}

function advanceLookahead() {
  const ahead = lookahead;
  if (ahead === null) {
    return;
  }

  while (!ahead.ended && ahead.tick < tick + LOOKAHEAD_DAYS) {
    for (const input of inputs.filter((i) => i.tick === ahead.tick)) {
      apply(ahead.run, input);
    }

    const result = ahead.run.step(1);
    ahead.tick = result.tick;
    ahead.ended = result.endedBy !== null;
    const page = ahead.run.chronicleAfter(ahead.seen);
    ahead.seen = page.seen;
    for (const entry of page.entries) {
      ahead.severity.set(entry.tick, Math.max(ahead.severity.get(entry.tick) ?? 0, severityOf(entry.kind)) as Severity);
    }
  }
}

function aheadOf(): Ahead {
  if (lookahead === null) {
    return { rolls: [], severity: 0 };
  }

  try {
    advanceLookahead();
    // A step lives the day the run is on (its tick) and rolls with it, so the next step's rolls carry the run's tick.
    const rolls = lookahead.run
      .snapshot()
      .anchors.filter((a) => a.rolledOn !== null && a.rolledOn >= tick)
      .map((a) => ({ anchor: a.id, inDays: a.rolledOn! - tick + 1 }));
    let severity: Severity = rolls.length > 0 ? 2 : 0;
    for (let day = tick; day < tick + LOOKAHEAD_DAYS; day++) {
      severity = Math.max(severity, lookahead.severity.get(day) ?? 0) as Severity;
    }

    return { rolls, severity };
  } catch {
    lookahead.run.end();
    lookahead = null;
    return { rolls: [], severity: 0 };
  }
}

function update(isStart = false) {
  if (run === null) {
    return;
  }

  const snapshot = run.snapshot();
  tick = snapshot.tick;
  const page = run.chronicleAfter(seen);
  seen = page.seen;
  const ahead = snapshot.endedBy === null ? aheadOf() : { rolls: [], severity: 0 as Severity };
  post({ kind: 'update', started: isStart, snapshot, entries: page.entries, ahead });
}

async function handle(request: Request) {
  const loaded = await core;
  switch (request.kind) {
    case 'start': {
      run?.end();
      run = null;
      const scenario = `/data/scenarios/${request.scenario}.json`;
      const files = await loaded.readScenarioFiles(scenario, read);
      run = loaded.start(scenario, files, request.seed);
      started = { scenario, files, seed: request.seed };
      inputs = [];
      seen = 0;
      tick = 0;
      const map = loaded.mapOf(scenario, files[scenario]);
      if (map !== null) {
        post({ kind: 'map', path: map, json: files[map] });
      }

      replayLookahead(loaded);
      update(true);
      break;
    }
    case 'step':
      run?.step(1);
      update();
      break;
    case 'place':
      if (run !== null) {
        run.place(request.anchor, request.shift);
        inputs.push({ tick, anchor: request.anchor, shift: request.shift });
        replayLookahead(loaded);
      }

      update();
      break;
    case 'withdraw':
      if (run !== null) {
        run.withdraw(request.anchor);
        inputs.push({ tick, anchor: request.anchor, shift: null });
        replayLookahead(loaded);
      }

      update();
      break;
  }
}

// Requests are handled one after another, in the order they came. The listener is added, not set as self.onmessage:
// dotnet.js takes a worker whose onmessage is set when it loads for one of the runtime's own threads, and then never
// starts the runtime.
let queue = Promise.resolve();
self.addEventListener('message', (event: MessageEvent<Request>) => {
  queue = queue
    .then(() => handle(event.data))
    .catch((e: unknown) => post({ kind: 'error', message: e instanceof Error ? e.message : String(e) }));
});

core.then(
  () => post({ kind: 'ready' }),
  (e: unknown) => post({ kind: 'error', message: `The core could not be loaded: ${e instanceof Error ? e.message : String(e)}` }),
);
