// Makes the characters' portraits for the map from the generated originals: each image in web/portraits/ (PNG, JPEG or
// WebP, any size, named by the character's id in the scenario, such as frodo.png) becomes a 512 by 512 JPEG in
// src/map/portraits/, cropped to a square about its centre, which the map picks up by itself (src/map/portraits.ts).
// The originals are large and stay out of git; the small JPEGs are committed. An image is made again only when its
// original is newer. Needs ImageMagick 7 (`magick`); without it, this says so and leaves the portraits as they are.
import { spawnSync } from 'node:child_process';
import { existsSync, mkdirSync, readdirSync, statSync } from 'node:fs';
import { basename, extname, join } from 'node:path';

const SIZE = 512;
const from = join(import.meta.dirname, '..', 'portraits');
const to = join(import.meta.dirname, '..', 'src', 'map', 'portraits');

if (!existsSync(from)) {
  console.log(`No originals in ${from}: the portraits stay as they are.`);
  process.exit(0);
}

const originals = readdirSync(from).filter((f) => /^\.(png|jpe?g|webp)$/i.test(extname(f)));
const stale = originals.filter((f) => {
  const made = join(to, `${basename(f, extname(f))}.jpg`);
  return !existsSync(made) || statSync(made).mtimeMs < statSync(join(from, f)).mtimeMs;
});

if (stale.length === 0) {
  console.log(`The ${originals.length} portraits are up to date.`);
  process.exit(0);
}

if (spawnSync('magick', ['-version']).status !== 0) {
  console.log(`ImageMagick 7 (magick) was not found, so ${stale.length} portraits were not made: ${stale.join(', ')}.`);
  process.exit(0);
}

mkdirSync(to, { recursive: true });
for (const file of stale) {
  const id = basename(file, extname(file)).toLowerCase();
  const made = join(to, `${id}.jpg`);
  const result = spawnSync(
    'magick',
    [join(from, file), '-resize', `${SIZE}x${SIZE}^`, '-gravity', 'center', '-extent', `${SIZE}x${SIZE}`, '-strip', '-quality', '85', made],
    { encoding: 'utf8' },
  );
  if (result.status !== 0) {
    console.error(`Could not make the portrait for ${id}: ${result.stderr}`);
    process.exit(1);
  }

  console.log(`Portrait made: ${id} (${Math.round(statSync(made).size / 1024)} KB).`);
}
