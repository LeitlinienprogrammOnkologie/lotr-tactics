// Golden runs in the browser's engine (ADR-0004, amendment of December 2026): plays each golden run through the
// published WebAssembly engine under Node, one tick at a time, with Fate's inputs made live on their ticks, reads the
// chronicle a page at a time as the viewer does, and compares it byte for byte with the chronicle in the golden file
// (tests/LotrTactics.Tests/GoldenRuns). Run `npm run golden`, which publishes the engine first.
//
// A golden file is what the CLI prints: the chronicle, then, after a blank line, the CLI's own army and Fate reports,
// which are not part of the chronicle. The check compares everything before that blank line. git may check the golden
// files out with CRLF line endings; the CLI writes "\n", so they are compared with "\n", as the .NET tests compare them.
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';
import { loadEngine, readScenarioFiles } from '../src/engine/engine.ts';

const web = fileURLToPath(new URL('..', import.meta.url));
const repo = join(web, '..');

type Input = { place: string; shift: number; tick: number } | { withdraw: string; tick: number };

interface GoldenRun {
  file: string;
  scenario: string;
  seed: string;
  fate: Input[];
}

// The same runs and inputs as the golden-run tests (HelmsDeepGoldenRunTests, HelmsDeepFateGoldenRunTests,
// RoadToRivendellTests and FateGoldenRunTests).
const goldenRuns: GoldenRun[] = [
  { file: 'road-to-rivendell.seed-1.txt', scenario: 'road-to-rivendell', seed: '1', fate: [] },
  {
    file: 'road-to-rivendell.seed-1.placements.txt',
    scenario: 'road-to-rivendell',
    seed: '1',
    fate: [
      { place: 'strider-joins-at-bree', shift: +15, tick: 0 },
      { withdraw: 'strider-joins-at-bree', tick: 1 },
      { place: 'strider-joins-at-bree', shift: -10, tick: 3 },
      { place: 'strider-joins-at-bree', shift: +20, tick: 7 },
    ],
  },
  { file: 'helms-deep.seed-1.txt', scenario: 'helms-deep', seed: '1', fate: [] },
  {
    file: 'helms-deep.seed-1.placements.txt',
    scenario: 'helms-deep',
    seed: '1',
    fate: [
      { place: 'hornburg-stormed', shift: +30, tick: 0 },
      { withdraw: 'hornburg-stormed', tick: 1 },
      { place: 'huorns-gather', shift: -50, tick: 1 },
      { place: 'dawn-at-the-hornburg', shift: +10, tick: 3 },
    ],
  },
];

const dotnetJs = pathToFileURL(join(web, 'public', '_framework', 'dotnet.js')).href;
const engine = await loadEngine(dotnetJs);
const readData = async (path: string) => readFileSync(join(repo, ...path.split('/').filter(Boolean)), 'utf8');

let failed = 0;
for (const golden of goldenRuns) {
  const started = performance.now();
  const scenario = `/data/scenarios/${golden.scenario}.json`;
  const run = engine.start(scenario, await readScenarioFiles(scenario, readData), golden.seed);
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

  const file = readFileSync(join(repo, 'tests', 'LotrTactics.Tests', 'GoldenRuns', golden.file), 'utf8').replaceAll('\r\n', '\n');
  const blank = file.indexOf('\n\n');
  const expected = Buffer.from(blank < 0 ? file : file.slice(0, blank + 1), 'utf8');
  const actual = Buffer.from(chronicle, 'utf8');
  const ms = Math.round(performance.now() - started);
  if (actual.equals(expected) && unplayed.length === 0) {
    console.log(`ok    ${golden.file}: ${actual.length} bytes, ${tick} ticks, ended by ${endedBy}, ${ms} ms`);
    continue;
  }

  failed++;
  console.log(`FAIL  ${golden.file}`);
  if (unplayed.length > 0) {
    console.log(`      the run ended on tick ${tick}, before Fate's inputs for ticks ${unplayed.map((i) => i.tick).join(', ')}`);
  }

  const expectedLines = expected.toString('utf8').split('\n');
  const actualLines = chronicle.split('\n');
  const differs = expectedLines.findIndex((l, i) => l !== actualLines[i]);
  const line = differs < 0 ? expectedLines.length : differs;
  console.log(`      first difference on line ${line + 1}:`);
  console.log(`      golden: ${JSON.stringify(expectedLines[line] ?? null)}`);
  console.log(`      engine: ${JSON.stringify(actualLines[line] ?? null)}`);
}

console.log(failed === 0 ? `All ${goldenRuns.length} golden runs match.` : `${failed} of ${goldenRuns.length} golden runs differ.`);
process.exit(failed === 0 ? 0 : 1);
