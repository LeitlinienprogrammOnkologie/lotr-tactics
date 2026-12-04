import assert from 'node:assert/strict';
import { readdirSync, readFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { test } from 'node:test';
import { fileURLToPath } from 'node:url';
import { initials } from './initials.ts';

const repo = fileURLToPath(new URL('../../..', import.meta.url));
const fixtures = join(repo, 'tests', 'LotrTactics.Tests', 'Fixtures');

interface Character {
  id: string;
  name: string;
}

/** The characters of a scenario file, and of the files a folder's scenario.json lists. */
function castOf(path: string): Character[] {
  const json = JSON.parse(readFileSync(path, 'utf8')) as { characters?: Character[]; files?: string[] } | Character[];
  if (Array.isArray(json)) {
    return json;
  }

  return [...(json.characters ?? []), ...(json.files ?? []).flatMap((file) => castOf(join(dirname(path), file)))];
}

const casts: Record<string, Character[]> = {
  'war-of-the-ring': castOf(join(repo, 'data', 'scenarios', 'war-of-the-ring', 'scenario.json')),
  ...Object.fromEntries(['road-to-rivendell', 'helms-deep', 'rohan-and-the-ents', 'the-ember-war'].map((slice) => [slice, castOf(join(fixtures, slice, 'scenarios', `${slice}.json`))])),
};

const portraits = new Set(readdirSync(new URL('./portraits', import.meta.url)).map((file) => file.replace(/\.jpg$/, '')));

test('every named character of every scenario the page offers without a portrait shows initials of one to three characters', () => {
  assert.ok(casts['war-of-the-ring'].length >= 70, `the War has ${casts['war-of-the-ring'].length} characters`);
  const shown = Object.values(casts)
    .flat()
    .filter((c) => !portraits.has(c.id))
    .map((c) => `${c.name}: ${initials(c.name)}`)
    .filter((line) => !/: [^?\s]{1,3}$/u.test(line));
  assert.deepEqual(shown, []);
});

test('every character of the War of the Ring and of the slices has a prompt to make a portrait from', () => {
  const prompts = readFileSync(join(repo, 'docs', 'portrait-prompts.md'), 'utf8');
  const headed = new Set([...prompts.matchAll(/^#{3,4} `([a-z0-9-]+)` — /gm)].map((m) => m[1]));
  const { 'the-ember-war': invented, ...middleEarth } = casts;
  assert.ok(invented.length > 0);
  const missing = [...new Set(Object.values(middleEarth).flat().map((c) => c.id))].filter((id) => !headed.has(id));
  assert.deepEqual(missing, []);
});
