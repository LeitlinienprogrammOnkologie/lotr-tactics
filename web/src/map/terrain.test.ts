import assert from 'node:assert/strict';
import { readdirSync, readFileSync } from 'node:fs';
import { join } from 'node:path';
import { test } from 'node:test';
import { fileURLToPath } from 'node:url';
import { drawnTerrains, wayOf } from './terrain.ts';

const repo = fileURLToPath(new URL('../../..', import.meta.url));

test('a route is drawn as the way its terrain is: a road, a track across open land, a mountain pass, a way underground or by water', () => {
  assert.deepEqual(
    ['highway', 'road', 'lane', 'fields', 'forest', 'downs', 'marsh', 'hills', 'plains', 'entwood', 'moor', 'waste', 'mountain', 'underground', 'river', 'sea'].map(
      (terrain) => `${terrain}: ${wayOf(terrain)}`,
    ),
    [
      'highway: highway',
      'road: road',
      'lane: lane',
      'fields: open',
      'forest: open',
      'downs: open',
      'marsh: open',
      'hills: open',
      'plains: open',
      'entwood: open',
      'moor: open',
      'waste: open',
      'mountain: pass',
      'underground: underground',
      'river: water',
      'sea: water',
    ],
  );
});

test('a terrain no map has yet is drawn as a track across open land', () => {
  assert.equal(wayOf('glacier'), 'open');
});

test('every terrain of every map the page serves is one the page knows how to draw', () => {
  const folders = [join(repo, 'data', 'maps'), ...['road-to-rivendell', 'helms-deep', 'rohan-and-the-ents', 'the-ember-war'].map((f) => join(repo, 'tests', 'LotrTactics.Tests', 'Fixtures', f, 'maps'))];
  const terrains = new Set<string>();
  for (const folder of folders) {
    for (const file of readdirSync(folder).filter((f) => f.endsWith('.json') && !f.endsWith('.import.json'))) {
      const map = JSON.parse(readFileSync(join(folder, file), 'utf8')) as { routes: { terrain: string }[] };
      map.routes.forEach((r) => terrains.add(r.terrain));
    }
  }

  assert.deepEqual([...terrains].filter((t) => !drawnTerrains.has(t)), []);
  assert.ok(terrains.has('highway') && terrains.size >= 16, `the maps have ${[...terrains].join(', ')}`);
});
