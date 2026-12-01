// The WebAssembly engine (src/LotrTactics.Web.Engine) as typed calls. The Web Worker uses it in the browser, and the
// golden check under Node, so both drive the engine the same way. It never touches the DOM.
import type {
  ChroniclePage,
  PlacementMade,
  RunSnapshot,
  StepResult,
  WithdrawalMade,
} from './types.ts';

/** RunExports as [JSExport] hands it to JavaScript: strings in and out. */
interface RunExports {
  Start(scenario: string, files: string, seed: string): number;
  Step(run: number, ticks: number): string;
  Place(run: number, anchor: string, shift: number): string;
  Withdraw(run: number, anchor: string): string;
  Snapshot(run: number): string;
  ChronicleAfter(run: number, seen: number, faction: string | null): string;
  End(run: number): void;
}

/** A scenario file and the files it references, keyed by full path, such as "/data/scenarios/helms-deep.json". */
export type ScenarioFiles = Record<string, string>;

/** A run in the engine. A call the core rejects throws an Error with the core's message. */
export class EngineRun {
  private readonly exports: RunExports;
  private readonly id: number;

  constructor(exports: RunExports, id: number) {
    this.exports = exports;
    this.id = id;
  }

  /** Simulates up to `ticks` ticks, fewer if the run ends first. */
  step(ticks = 1): StepResult {
    return JSON.parse(this.exports.Step(this.id, ticks)) as StepResult;
  }

  /** Fate places on `anchor` on the current tick, to shift its probability by `shift` percentage points. */
  place(anchor: string, shift: number): PlacementMade {
    return JSON.parse(this.exports.Place(this.id, anchor, shift)) as PlacementMade;
  }

  /** Fate takes back every placement standing on `anchor`, on the current tick. */
  withdraw(anchor: string): WithdrawalMade {
    return JSON.parse(this.exports.Withdraw(this.id, anchor)) as WithdrawalMade;
  }

  snapshot(): RunSnapshot {
    return JSON.parse(this.exports.Snapshot(this.id)) as RunSnapshot;
  }

  /** The entries after the first `seen` of the true chronicle, all of them or those `faction` knows of. */
  chronicleAfter(seen: number, faction: string | null = null): ChroniclePage {
    return JSON.parse(this.exports.ChronicleAfter(this.id, seen, faction)) as ChroniclePage;
  }

  /** Lets the engine forget the run. */
  end(): void {
    this.exports.End(this.id);
  }
}

export class Engine {
  private readonly exports: RunExports;

  constructor(exports: RunExports) {
    this.exports = exports;
  }

  /** Starts a run of the scenario at `scenario`, a key of `files`. The seed is a decimal string, as seeds are 64-bit. */
  start(scenario: string, files: ScenarioFiles, seed: string): EngineRun {
    return new EngineRun(this.exports, this.exports.Start(scenario, JSON.stringify(files), seed));
  }
}

/** The part of dotnet.js's API the engine needs. */
interface DotnetModule {
  dotnet: {
    create(): Promise<{ getAssemblyExports(assembly: string): Promise<unknown> }>;
  };
}

/**
 * Loads the runtime from `dotnetJs`, the URL of the published engine's _framework/dotnet.js (an http URL in the
 * browser, a file URL under Node), and the engine's exports with it.
 */
export async function loadEngine(dotnetJs: string): Promise<Engine> {
  const { dotnet } = (await import(/* @vite-ignore */ dotnetJs)) as DotnetModule;
  const runtime = await dotnet.create();
  const assembly = (await runtime.getAssemblyExports('LotrTactics.Web.Engine.dll')) as {
    LotrTactics: { Web: { Engine: { RunExports: RunExports } } };
  };
  return new Engine(assembly.LotrTactics.Web.Engine.RunExports);
}

/**
 * Reads the scenario file at `scenario`, a full path such as "/data/scenarios/helms-deep.json", and the calendar and
 * map it references, through `read`. Each reference is resolved against the scenario's folder, as the core's
 * DataFile.Resolve resolves it, so the engine is asked for the same paths.
 */
export async function readScenarioFiles(scenario: string, read: (path: string) => Promise<string>): Promise<ScenarioFiles> {
  const text = await read(scenario);
  const files: ScenarioFiles = { [scenario]: text };
  const references = JSON.parse(text) as { calendar?: unknown; map?: unknown };
  for (const reference of [references.calendar, references.map]) {
    if (typeof reference === 'string') {
      const path = decodeURIComponent(new URL(reference, `file://${scenario}`).pathname);
      files[path] = await read(path);
    }
  }

  return files;
}
