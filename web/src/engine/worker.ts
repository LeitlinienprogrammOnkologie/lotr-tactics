// The engine's Web Worker (ADR-0004): it loads the WebAssembly engine and runs the run, so however long a tick takes,
// the page never waits on one. While a run plays it simulates a tick, posts the update and lets the next tick wait
// PACE_MS, so the page's requests to place or withdraw come in between ticks and take effect on the next one.
import { loadEngine, readScenarioFiles, type EngineRun } from './engine.ts';
import type { Request, Response } from './protocol.ts';

const PACE_MS = 300;

const origin = self.location.origin;
const engine = loadEngine(new URL('/_framework/dotnet.js', origin).href);

let run: EngineRun | null = null;
let seen = 0;
let playing = false;
let timer: ReturnType<typeof setTimeout> | undefined;

const post = (response: Response) => self.postMessage(response);

async function read(path: string): Promise<string> {
  const response = await fetch(new URL(path, origin));
  if (!response.ok) {
    throw new Error(`Could not read ${path}: ${response.status} ${response.statusText}. Did \`npm run engine\` copy the data?`);
  }

  return response.text();
}

function update(started = false) {
  if (run === null) {
    return;
  }

  const snapshot = run.snapshot();
  const page = run.chronicleAfter(seen);
  seen = page.seen;
  if (snapshot.endedBy !== null) {
    stop();
  }

  post({ kind: 'update', started, snapshot, entries: page.entries, playing });
}

function stop() {
  playing = false;
  clearTimeout(timer);
}

function playTick() {
  if (run === null || !playing) {
    return;
  }

  try {
    run.step(1);
    update();
  } catch (e) {
    stop();
    post({ kind: 'error', message: (e as Error).message });
    return;
  }

  if (playing) {
    timer = setTimeout(playTick, PACE_MS);
  }
}

async function handle(request: Request) {
  const loaded = await engine;
  switch (request.kind) {
    case 'start': {
      stop();
      run?.end();
      run = null;
      const scenario = `/data/scenarios/${request.scenario}.json`;
      run = loaded.start(scenario, await readScenarioFiles(scenario, read), request.seed);
      seen = 0;
      update(true);
      break;
    }
    case 'step':
      stop();
      run?.step(1);
      update();
      break;
    case 'play':
      if (run !== null && !playing) {
        playing = true;
        playTick();
      }
      break;
    case 'pause':
      stop();
      update();
      break;
    case 'place':
      run?.place(request.anchor, request.shift);
      update();
      break;
    case 'withdraw':
      run?.withdraw(request.anchor);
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

engine.then(
  () => post({ kind: 'ready' }),
  (e: unknown) => post({ kind: 'error', message: `The engine could not be loaded: ${e instanceof Error ? e.message : String(e)}` }),
);
