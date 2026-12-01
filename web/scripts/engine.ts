// Publishes the WebAssembly engine (src/LotrTactics.Web.Engine) and copies what the page needs into public/:
// the engine's _framework folder, and the scenario, map and calendar files from data/. Never data/gis/: the positions
// derived from ME-GIS stay local (design §13), and the .import.json files only say how a map was imported.
import { spawnSync } from 'node:child_process';
import { cpSync, mkdirSync, readdirSync, rmSync } from 'node:fs';
import { join } from 'node:path';
import { fileURLToPath } from 'node:url';

const web = fileURLToPath(new URL('..', import.meta.url));
const repo = join(web, '..');
const project = join(repo, 'src', 'LotrTactics.Web.Engine');

const publish = spawnSync('dotnet', ['publish', project, '-c', 'Release', '--nologo', '-v', 'q'], { stdio: 'inherit' });
if (publish.status !== 0) {
  process.exit(publish.status ?? 1);
}

const framework = join(project, 'bin', 'Release', 'net10.0', 'publish', 'wwwroot', '_framework');
const publicFramework = join(web, 'public', '_framework');
rmSync(publicFramework, { recursive: true, force: true });
// The precompressed .br and .gz copies are for a production server; Vite serves the plain files.
cpSync(framework, publicFramework, { recursive: true, filter: (source) => !/\.(br|gz)$/.test(source) });

const publicData = join(web, 'public', 'data');
rmSync(publicData, { recursive: true, force: true });
for (const folder of ['scenarios', 'maps', 'calendars']) {
  mkdirSync(join(publicData, folder), { recursive: true });
  for (const file of readdirSync(join(repo, 'data', folder))) {
    if (file.endsWith('.json') && !file.endsWith('.import.json')) {
      cpSync(join(repo, 'data', folder, file), join(publicData, folder, file));
    }
  }
}

console.log(`Engine published to ${publicFramework}; scenarios, maps and calendars copied to ${publicData}.`);
