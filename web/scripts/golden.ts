// Golden runs in the browser (ADR-0004, amendment of December 2026): plays each golden run through the core in
// WebAssembly under Node, one tick at a time, with Fate's inputs made live on their ticks, reads the
// chronicle a page at a time as the viewer does, and compares it byte for byte with the chronicle in the golden file
// (tests/LotrTactics.Tests/GoldenRuns), where golden-runs.json defines the runs and their inputs for the .NET tests
// and this check alike. Run `npm run golden`, which publishes the core first.
//
// The invented world's run is also played from a folder (spec "Scenarios in folders"): its scenario file split here into a
// scenario.json and the files it lists, which the core names and nothing lists a directory for.
//
// A golden file is what the CLI prints: the chronicle, then, after a blank line, the CLI's own army and Fate reports,
// which are not part of the chronicle. The check compares everything before that blank line. git may check the golden
// files out with CRLF line endings; the CLI writes "\n", so they are compared with "\n", as the .NET tests compare them.
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';
import { loadCore } from '../src/core/core.ts';

const web = fileURLToPath(new URL('..', import.meta.url));
const repo = join(web, '..');

type Input = { place: string; shift: number; tick: number } | { withdraw: string; tick: number };

interface GoldenRun {
  file: string;
  scenario: string;
  seed: string;
  fate: Input[];
}

// The golden runs and their inputs, as the .NET golden-run tests read them (GoldenRuns/GoldenRun.cs).
const goldenFolder = join(repo, 'tests', 'LotrTactics.Tests', 'GoldenRuns');
const goldenRuns = JSON.parse(readFileSync(join(goldenFolder, 'golden-runs.json'), 'utf8')) as GoldenRun[];

const dotnetJs = pathToFileURL(join(web, 'public', '_framework', 'dotnet.js')).href;
const core = await loadCore(dotnetJs);
// The files as the page serves them: `npm run core` copies the slices' fixtures into public/data/ before this check.
const readData = async (path: string) => readFileSync(join(web, 'public', ...path.split('/').filter(Boolean)), 'utf8');

/**
 * The texts of the single-file scenario `text` as a folder at `folder`, one level below the file's own, by full path: a file
 * for each of its lists, and scenario.json, which lists them and holds the rest.
 */
function asFolder(text: string, folder: string): Record<string, string> {
  const scenario = JSON.parse(text.replaceAll('"../', '"../../')) as Record<string, unknown>;
  const files: Record<string, string> = {};
  const lists = ['factions', 'characters', 'companies', 'items', 'places', 'armies', 'anchors'].filter((list) => list in scenario);
  for (const list of lists) {
    files[`${folder}/lists/${list}.json`] = JSON.stringify({ [list]: scenario[list], ...(list === 'anchors' ? { arc: 'The war' } : {}) });
    delete scenario[list];
  }

  files[`${folder}/scenario.json`] = JSON.stringify({ ...scenario, files: lists.map((list) => `lists/${list}.json`) });
  return files;
}

const runs = [];
for (const golden of goldenRuns) {
  const path = `/data/scenarios/${golden.scenario}.json`;
  runs.push({ golden, name: golden.file, scenario: path, read: readData });
  if (golden.scenario === 'the-ember-war') {
    const folder = `/data/scenarios/${golden.scenario}`;
    const texts = asFolder(await readData(path), folder);
    const read = async (file: string) => texts[file] ?? (await readData(file));
    runs.push({ golden, name: `${golden.file} from a folder`, scenario: `${folder}/scenario.json`, read });
  }
}

let failed = 0;
for (const { golden, name, scenario, read: readFile } of runs) {
  const started = performance.now();
  const run = core.start(scenario, await core.readScenarioFiles(scenario, readFile), golden.seed);
  let chronicle = '';
  let seen = 0;
  let tick = 0;
  let endedBy: string | null = null;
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

    ({ tick, endedBy } = run.step(1));
    read();
  }

  const unplayed = golden.fate.filter((i) => i.tick > tick);
  run.end();

  const file = readFileSync(join(goldenFolder, golden.file), 'utf8').replaceAll('\r\n', '\n');
  const blank = file.indexOf('\n\n');
  const expected = Buffer.from(blank < 0 ? file : file.slice(0, blank + 1), 'utf8');
  const actual = Buffer.from(chronicle, 'utf8');
  const ms = Math.round(performance.now() - started);
  if (actual.equals(expected) && unplayed.length === 0) {
    console.log(`ok    ${name}: ${actual.length} bytes, ${tick} ticks, ended by ${endedBy}, ${ms} ms`);
    continue;
  }

  failed++;
  console.log(`FAIL  ${name}`);
  if (unplayed.length > 0) {
    console.log(`      the run ended on tick ${tick}, before Fate's inputs for ticks ${unplayed.map((i) => i.tick).join(', ')}`);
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
