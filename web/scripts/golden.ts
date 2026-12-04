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
import { existsSync, readFileSync } from 'node:fs';
import { join } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';
import { isDeepStrictEqual } from 'node:util';
import { loadCore } from '../src/core/core.ts';
import type { AnchorSnapshot, FateSnapshot, RunSnapshot } from '../src/core/types.ts';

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
    for (const input of golden.fate.filter((i) => i.tick === tick)) {
      if ('place' in input) {
        run.place(input.place, input.shift);
      } else {
        run.withdraw(input.withdraw);
      }
    }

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

console.log(failed === 0 ? `All ${runs.length} golden runs match.` : `${failed} of ${runs.length} golden runs differ.`);
process.exit(failed === 0 ? 0 : 1);
