// Golden runs in the browser (ADR-0004, amendment of December 2026): plays each golden run through the core in
// WebAssembly under Node, one tick at a time, with Fate's inputs made live on their ticks, reads the
// chronicle a page at a time as the viewer does, and compares it byte for byte with the chronicle in the golden file
// (tests/LotrTactics.Tests/GoldenRuns), where golden-runs.json defines the runs and their inputs for the .NET tests
// and this check alike. Run `npm run golden`, which publishes the core first.
//
// Where golden-runs.json gives the probabilities anchors rolled at, they are compared to the last bit. Fate's points move a
// hinge's odds by a power (ADR-0010), and a chronicle would hardly show one worked out a little differently here. Where it gives
// part of a snapshot, what the exports say on that tick, once Fate's inputs for it are made, is compared with that.
//
// The invented world's runs are also played from a folder (spec "Scenarios in folders"): its scenario file split here into a
// scenario.json and the files it lists, which the core names and nothing lists a directory for. The War of the Ring's run is
// played from its folder in the repository's data/, as the .NET tests play it.
//
// A golden file is what the CLI prints: the chronicle, then, after a blank line, the CLI's own army and Fate reports,
// which are not part of the chronicle. The check compares everything before that blank line. git may check the golden
// files out with CRLF line endings; the CLI writes "\n", so they are compared with "\n", as the .NET tests compare them.
//
// Where the odds price Fate's points, the viewer works out from the snapshot which of a hinge's buttons are off, and why
// (src/watch/fate.ts), beside the core's own rules for placing (FatePrice, FateAccount). So the check also holds the two to the
// same answers on the golden runs: on each day of a fixture's run, and on the first day of a scenario from data/, whose runs are
// long, the viewer must offer a point for or against an anchor exactly when the core takes it (fateDisagreements, below).
import { existsSync, readFileSync } from 'node:fs';
import { join } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';
import { isDeepStrictEqual } from 'node:util';
import { loadCore, type CoreRun, type ScenarioFiles } from '../src/core/core.ts';
import type { AnchorSnapshot, FateSnapshot, RunSnapshot } from '../src/core/types.ts';
import { isToCome } from '../src/watch/anchors.ts';
import { canEverPlace, whyNotPlace } from '../src/watch/fate.ts';

const web = fileURLToPath(new URL('..', import.meta.url));
const repo = join(web, '..');

type Input = { place: string; shift: number; tick: number } | { withdraw: string; tick: number };

interface GoldenRun {
  file: string;
  scenario: string;
  seed: string;
  fate: Input[];
  rolledAt?: { anchor: string; probability: number }[];
  snapshot?: { tick: number; anchors: AnchorSnapshot[]; fate: FateSnapshot };
}

// The golden runs and their inputs, as the .NET golden-run tests read them (GoldenRuns/GoldenRun.cs).
const goldenFolder = join(repo, 'tests', 'LotrTactics.Tests', 'GoldenRuns');
const goldenRuns = JSON.parse(readFileSync(join(goldenFolder, 'golden-runs.json'), 'utf8')) as GoldenRun[];

const dotnetJs = pathToFileURL(join(web, 'public', '_framework', 'dotnet.js')).href;
const core = await loadCore(dotnetJs);
// The files as the page serves them: `npm run core` copies the slices' fixtures into public/data/ before this check.
const readData = async (path: string) => readFileSync(join(web, 'public', ...path.split('/').filter(Boolean)), 'utf8');
// The repository's own data/, as the .NET golden-run tests read it, for a scenario that is no slice's fixture, such as the
// War of the Ring, a folder in data/scenarios/ with its scenario.json.
const readRepoData = async (path: string) => readFileSync(join(repo, ...path.split('/').filter(Boolean)), 'utf8');
const isFixture = (scenario: string) => existsSync(join(repo, 'tests', 'LotrTactics.Tests', 'Fixtures', scenario));

/** The arc every anchor belongs to in the folder form, as its file there names it. */
const folderArc = 'The war';

/**
 * The texts of the single-file scenario `text` as a folder at `folder`, one level below the file's own, by full path: a file
 * for each of its lists, and scenario.json, which lists them and holds the rest.
 */
function asFolder(text: string, folder: string): Record<string, string> {
  const scenario = JSON.parse(text.replaceAll('"../', '"../../')) as Record<string, unknown>;
  const files: Record<string, string> = {};
  const lists = ['factions', 'characters', 'companies', 'items', 'places', 'armies', 'anchors'].filter((list) => list in scenario);
  for (const list of lists) {
    files[`${folder}/lists/${list}.json`] = JSON.stringify({ [list]: scenario[list], ...(list === 'anchors' ? { arc: folderArc } : {}) });
    delete scenario[list];
  }

  files[`${folder}/scenario.json`] = JSON.stringify({ ...scenario, files: lists.map((list) => `lists/${list}.json`) });
  return files;
}

const runs = [];
for (const golden of goldenRuns) {
  if (!isFixture(golden.scenario)) {
    const scenario = `/data/scenarios/${golden.scenario}/scenario.json`;
    runs.push({ golden, name: golden.file, scenario, read: readRepoData, arc: undefined });
    continue;
  }

  const path = `/data/scenarios/${golden.scenario}.json`;
  runs.push({ golden, name: golden.file, scenario: path, read: readData, arc: undefined });
  if (golden.scenario === 'the-ember-war') {
    const folder = `/data/scenarios/${golden.scenario}`;
    const texts = asFolder(await readData(path), folder);
    const read = async (file: string) => texts[file] ?? (await readData(file));
    runs.push({ golden, name: `${golden.file} from a folder`, scenario: `${folder}/scenario.json`, read, arc: folderArc });
  }
}

/** What `snapshot` holds of what `golden` pins, where it differs: each as the two JSON texts. `arc` is what its anchors' arc should be. */
function snapshotDifferences(golden: NonNullable<GoldenRun['snapshot']>, snapshot: RunSnapshot | null, arc: string | undefined) {
  const pairs: [unknown, unknown][] = [[golden.fate, snapshot?.fate]];
  for (const anchor of golden.anchors) {
    pairs.push([arc === undefined ? anchor : { ...anchor, arc }, snapshot?.anchors.find((a) => a.id === anchor.id)]);
  }

  return pairs.filter(([expected, actual]) => !isDeepStrictEqual(expected, actual)).map((pair) => pair.map((side) => JSON.stringify(side)));
}

/** Makes Fate's inputs that `golden` gives for `tick` in `run`, which stands on that tick. */
function makeInputs(run: CoreRun, golden: GoldenRun, tick: number) {
  for (const input of golden.fate.filter((i) => i.tick === tick)) {
    if ('place' in input) {
      run.place(input.place, input.shift);
    } else {
      run.withdraw(input.withdraw);
    }
  }
}

type Point = 1 | -1;

/** Why the viewer has no button for `point` on the anchor `id` in `snapshot`, or null if it offers one (WarAnchors.tsx). */
function whyTheViewerRefuses(snapshot: RunSnapshot, id: string, point: Point): string | null {
  const anchor = snapshot.anchors.find((a) => a.id === id)!;
  return canEverPlace(anchor, snapshot.fate) ? whyNotPlace(anchor, snapshot.fate, point) : 'no point can go there';
}

/** Why the core refuses `point` on the anchor `id`, which leaves `run` as it was, or null if it takes it. */
function whyTheCoreRefuses(run: CoreRun, id: string, point: Point): string | null {
  try {
    run.place(id, point);
    return null;
  } catch (e) {
    return (e instanceof Error ? e.message : String(e)).split('\n')[0];
  }
}

/**
 * Where the viewer and the core disagree on whether a point can go on an anchor, on the day `tick` of a run that `replay`
 * brings there afresh each time it's called. For each direction, on a run of its own, every anchor but a hinge that has rolled
 * or can no longer roll is tried in turn, a point at a time in that direction, and the other way after each, until a point in
 * that direction is refused. So the points come up against the limit on one hinge, the other way standing there, and the
 * budget running out over several. The viewer offers no buttons on the anchors left out, and the core would take a point there
 * as too late. A point refused leaves the run as it was, so it can go on.
 */
function fateDisagreements(replay: () => CoreRun, tick: number): { tried: number; disagreements: string[] } {
  let tried = 0;
  const disagreements: string[] = [];
  /** Whether the core takes `point`, or null if the viewer says otherwise. */
  const tryPoint = (run: CoreRun, id: string, point: Point): boolean | null => {
    tried++;
    const viewer = whyTheViewerRefuses(run.snapshot(), id, point);
    const core = whyTheCoreRefuses(run, id, point);
    if ((viewer === null) === (core === null)) {
      return core === null;
    }

    const said = (why: string | null, who: string) => (why === null ? `${who} offers it` : `${who} refuses it: ${why}`);
    disagreements.push(`day ${tick}, ${point > 0 ? '+1' : '-1'} on ${id}: ${said(viewer, 'the viewer')}, but ${said(core, 'the core')}`);
    return null;
  };

  for (const direction of [1, -1] as const) {
    const run = replay();
    try {
      tries: for (const anchor of run.snapshot().anchors.filter((a) => isToCome(a) || !canEverPlace(a, run.snapshot().fate))) {
        for (;;) {
          const taken = tryPoint(run, anchor.id, direction);
          const otherWay = taken === null ? null : tryPoint(run, anchor.id, -direction as Point);
          if (taken === null || otherWay === null) {
            break tries;
          }

          if (!taken || otherWay) {
            break;
          }
        }
      }
    } finally {
      run.end();
    }
  }

  return { tried, disagreements };
}

let failed = 0;
for (const { golden, name, scenario, read: readFile, arc } of runs) {
  const started = performance.now();
  const run = core.start(scenario, await core.readScenarioFiles(scenario, readFile), golden.seed);
  let chronicle = '';
  let seen = 0;
  let tick = 0;
  let endedBy: string | null = null;
  let pinned: RunSnapshot | null = null;
  const read = () => {
    const page = run.chronicleAfter(seen);
    chronicle += page.entries.map((entry) => entry.text + '\n').join('');
    seen = page.seen;
  };

  read();
  while (endedBy === null) {
    makeInputs(run, golden, tick);
    if (tick === golden.snapshot?.tick) {
      pinned = run.snapshot();
    }

    ({ tick, endedBy } = run.step(1));
    read();
  }

  const unplayed = golden.fate.filter((i) => i.tick > tick);
  const rolled = run.snapshot().anchors.filter((a) => a.rolledOn !== null);
  const rolls = (golden.rolledAt ?? []).map((r) => ({ ...r, here: rolled.find((a) => a.id === r.anchor)?.probability }));
  const rolledOtherwise = rolls.filter((r) => r.here !== r.probability);
  const toldOtherwise = golden.snapshot === undefined ? [] : snapshotDifferences(golden.snapshot, pinned, arc);
  run.end();

  const file = readFileSync(join(goldenFolder, golden.file), 'utf8').replaceAll('\r\n', '\n');
  const blank = file.indexOf('\n\n');
  const expected = Buffer.from(blank < 0 ? file : file.slice(0, blank + 1), 'utf8');
  const actual = Buffer.from(chronicle, 'utf8');
  const ms = Math.round(performance.now() - started);
  if (actual.equals(expected) && unplayed.length === 0 && rolledOtherwise.length === 0 && toldOtherwise.length === 0) {
    const at =
      rolls.map((r) => `, ${r.anchor} rolled at ${r.here}`).join('') +
      (golden.snapshot === undefined ? '' : `, the snapshot on tick ${golden.snapshot.tick} as pinned`);
    console.log(`ok    ${name}: ${actual.length} bytes, ${tick} ticks, ended by ${endedBy}${at}, ${ms} ms`);
    continue;
  }

  failed++;
  console.log(`FAIL  ${name}`);
  if (unplayed.length > 0) {
    console.log(`      the run ended on tick ${tick}, before Fate's inputs for ticks ${unplayed.map((i) => i.tick).join(', ')}`);
  }

  for (const roll of rolledOtherwise) {
    console.log(`      ${roll.anchor} rolled at ${roll.here ?? 'no probability, as it never rolled'}, and at ${roll.probability} natively`);
  }

  for (const [there, here] of toldOtherwise) {
    console.log(`      the snapshot on tick ${golden.snapshot?.tick} differs:`);
    console.log(`      golden: ${there}`);
    console.log(`      core:   ${here ?? 'nothing'}`);
  }

  if (actual.equals(expected)) {
    continue;
  }

  const expectedLines = expected.toString('utf8').split('\n');
  const actualLines = chronicle.split('\n');
  const differs = expectedLines.findIndex((l, i) => l !== actualLines[i]);
  const line = differs < 0 ? expectedLines.length : differs;
  console.log(`      first difference on line ${line + 1}:`);
  console.log(`      golden: ${JSON.stringify(expectedLines[line] ?? null)}`);
  console.log(`      core:   ${JSON.stringify(actualLines[line] ?? null)}`);
}

let disagreed = 0;
for (const { golden, scenario, read: readFile, arc } of runs) {
  if (arc !== undefined) {
    continue; // The folder form plays the same run.
  }

  const started = performance.now();
  const files: ScenarioFiles = await core.readScenarioFiles(scenario, readFile);
  const run = core.start(scenario, files, golden.seed);
  if (run.snapshot().fate.odds === undefined) {
    run.end();
    continue;
  }

  const everyDay = isFixture(golden.scenario);
  let [tick, endedBy, tried, days] = [0, null as string | null, 0, 0];
  const found: string[] = [];
  while (endedBy === null && (everyDay || tick === 0)) {
    makeInputs(run, golden, tick);
    const day = tick;
    const replay = () => {
      const again = core.start(scenario, files, golden.seed);
      for (let at = 0; ; ) {
        makeInputs(again, golden, at);
        if (at === day) {
          return again;
        }

        ({ tick: at } = again.step(1));
      }
    };
    const { tried: today, disagreements } = fateDisagreements(replay, day);
    [tried, days] = [tried + today, days + 1];
    found.push(...disagreements);
    ({ tick, endedBy } = run.step(1));
  }

  run.end();
  const ms = Math.round(performance.now() - started);
  if (found.length === 0) {
    console.log(`ok    Fate's buttons agree with the core on ${golden.file}: ${tried} points tried on ${days === 1 ? 'the first day' : `${days} days`}, ${ms} ms`);
    continue;
  }

  disagreed++;
  console.log(`FAIL  Fate's buttons disagree with the core on ${golden.file}`);
  for (const disagreement of found.slice(0, 10)) {
    console.log(`      ${disagreement}`);
  }
}

console.log(failed === 0 ? `All ${runs.length} golden runs match.` : `${failed} of ${runs.length} golden runs differ.`);
console.log(disagreed === 0 ? "Fate's buttons agree with the core." : `Fate's buttons disagree with the core on ${disagreed} golden runs.`);
process.exit(failed === 0 && disagreed === 0 ? 0 : 1);
