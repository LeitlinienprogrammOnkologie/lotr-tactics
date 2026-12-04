// The core in WebAssembly (src/LotrTactics.Browser) as typed calls. The Web Worker uses it in the browser, and the
// golden check under Node, so both drive the core the same way. It never touches the DOM.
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
  Resolve(scenario: string, reference: string): string;
  References(scenario: string, text: string): string;
  Step(run: number, ticks: number): string;
  PlayOn(run: number): string;
  Place(run: number, anchor: string, shift: number): string;
  Withdraw(run: number, anchor: string): string;
  Snapshot(run: number): string;
  ChronicleAfter(run: number, seen: number, faction: string | null): string;
  End(run: number): void;
}

/** A scenario file and the files it references, keyed by full path, such as "/data/scenarios/helms-deep.json". */
export type ScenarioFiles = Record<string, string>;

/** A run in the core. A call the core rejects throws an Error with the core's message. */
export class CoreRun {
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

  /** Plays the run on by a day after its ending, with no ending checked again and Fate closed. A run that isn't over rejects it. */
  playOn(): StepResult {
    return JSON.parse(this.exports.PlayOn(this.id)) as StepResult;
  }

  /**
   * Fate places on `anchor` on the current tick, to shift its probability by `shift` percentage points, or with `shift` whole
   * points for or against a hinge where the scenario prices them by the odds.
   */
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

  /** Lets the core forget the run. */
  end(): void {
    this.exports.End(this.id);
  }
}

export class Core {
  private readonly exports: RunExports;

  constructor(exports: RunExports) {
    this.exports = exports;
  }

  /** Starts a run of the scenario at `scenario`, a key of `files`. The seed is a decimal string, as seeds are 64-bit. */
  start(scenario: string, files: ScenarioFiles, seed: string): CoreRun {
    return new CoreRun(this.exports, this.exports.Start(scenario, JSON.stringify(files), seed));
  }

  /**
   * Reads the scenario file at `scenario`, a full path such as "/data/scenarios/helms-deep.json", and the files it
   * references, through `read`: its calendar, map and incidents, and for a scenario in a folder, the files its
   * scenario.json lists. The core says which they are (ScenarioFile.References), so the files are keyed by the paths
   * `start` will ask for.
   */
  async readScenarioFiles(scenario: string, read: (path: string) => Promise<string>): Promise<ScenarioFiles> {
    const text = await read(scenario);
    const files: ScenarioFiles = { [scenario]: text };
    const references = JSON.parse(this.exports.References(scenario, text)) as { files: string[] };
    for (const path of references.files) {
      files[path] = await read(path);
    }

    return files;
  }

  /** The full path of the map the scenario file at `scenario`, with the text `text`, references, or null if it has none. */
  mapOf(scenario: string, text: string): string | null {
    const { map } = JSON.parse(text) as { map?: unknown };
    return typeof map === 'string' ? this.exports.Resolve(scenario, map) : null;
  }
}

/** The part of dotnet.js's API the core needs. */
interface DotnetModule {
  dotnet: {
    create(): Promise<{ getAssemblyExports(assembly: string): Promise<unknown> }>;
  };
}

/**
 * Loads the runtime from `dotnetJs`, the URL of the published core's _framework/dotnet.js (an http URL in the
 * browser, a file URL under Node), and the core's exports with it.
 */
export async function loadCore(dotnetJs: string): Promise<Core> {
  const { dotnet } = (await import(/* @vite-ignore */ dotnetJs)) as DotnetModule;
  const runtime = await dotnet.create();
  const assembly = (await runtime.getAssemblyExports('LotrTactics.Browser.dll')) as {
    LotrTactics: { Browser: { RunExports: RunExports } };
  };
  return new Core(assembly.LotrTactics.Browser.RunExports);
}
