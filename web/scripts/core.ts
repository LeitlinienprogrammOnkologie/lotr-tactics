// Publishes the core for the browser (src/LotrTactics.Browser) and copies what the page needs into public/: its
// _framework folder, the scenario, map, incidents and calendar files of data/ (the War of the Ring) and of the slices'
// fixtures in tests/LotrTactics.Tests/Fixtures/, each laid out as data/ is, and the positions files in data/gis/positions/
// if the map import has written them here. Those hold coordinates derived from ME-GIS, so their copy is gitignored like
// the originals and the page is never deployed (design §13). The raw layers and the .import.json files are not copied.
import { spawnSync } from 'node:child_process';
import { cpSync, existsSync, mkdirSync, readdirSync, readFileSync, rmSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';

const web = fileURLToPath(new URL('..', import.meta.url));
const repo = join(web, '..');
const project = join(repo, 'src', 'LotrTactics.Browser');

const publish = spawnSync('dotnet', ['publish', project, '-c', 'Release', '--nologo', '-v', 'q'], { stdio: 'inherit' });
if (publish.status !== 0) {
  process.exit(publish.status ?? 1);
}

const framework = join(project, 'bin', 'Release', 'net10.0', 'publish', 'wwwroot', '_framework');
const publicFramework = join(web, 'public', '_framework');
rmSync(publicFramework, { recursive: true, force: true });
// The precompressed .br and .gz copies are for a production server; Vite serves the plain files.
cpSync(framework, publicFramework, { recursive: true, filter: (source) => !/\.(br|gz)$/.test(source) });

// data/ holds the War of the Ring, and each slice's fixture is laid out as data/ is, so the page serves them all merged
// under /data/, as before they moved. A file two of them hold, such as the Shire Reckoning, must be the same in both.
const fixtures = join(repo, 'tests', 'LotrTactics.Tests', 'Fixtures');
const sources = [join(repo, 'data'), ...readdirSync(fixtures).map((slice) => join(fixtures, slice))];
const publicData = join(web, 'public', 'data');
rmSync(publicData, { recursive: true, force: true });
const copiedFrom = new Map<string, string>();
for (const source of sources) {
  for (const folder of ['scenarios', 'maps', 'calendars', 'incidents']) {
    mkdirSync(join(publicData, folder), { recursive: true });
    const from = join(source, folder);
    // With subfolders: a scenario may be a folder of files.
    const files = existsSync(from) ? readdirSync(from, { recursive: true, encoding: 'utf8' }) : [];
    for (const file of files) {
      if (file.endsWith('.json') && !file.endsWith('.import.json')) {
        const to = join(publicData, folder, file);
        const before = copiedFrom.get(to);
        if (before !== undefined && readFileSync(before, 'utf8') !== readFileSync(join(from, file), 'utf8')) {
          console.error(`${join(from, file)} and ${before} are both served as /data/${folder}/${file}, but they differ.`);
          process.exit(1);
        }

        mkdirSync(dirname(to), { recursive: true });
        cpSync(join(from, file), to);
        copiedFrom.set(to, join(from, file));
      }
    }
  }
}

const positions = join(repo, 'data', 'gis', 'positions');
const publicPositions = join(web, 'public', 'gis', 'positions');
rmSync(join(web, 'public', 'gis'), { recursive: true, force: true });
const found = existsSync(positions) ? readdirSync(positions).filter((file) => file.endsWith('.json')) : [];
if (found.length > 0) {
  mkdirSync(publicPositions, { recursive: true });
  for (const file of found) {
    cpSync(join(positions, file), join(publicPositions, file));
  }
}

console.log(`Core published to ${publicFramework}; scenarios, maps, calendars and incidents copied to ${publicData}.`);
console.log(
  found.length > 0
    ? `Map positions copied to ${publicPositions}: ${found.join(', ')}.`
    : 'No map positions found, so the map is schematic. For the real geography, run tools/fetch-map-data.ps1 and the map import.',
);
