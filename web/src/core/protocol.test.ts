import assert from 'node:assert/strict';
import { existsSync } from 'node:fs';
import { join } from 'node:path';
import { test } from 'node:test';
import { fileURLToPath } from 'node:url';
import { scenarioPath, scenarios } from './protocol.ts';

const repo = fileURLToPath(new URL('../../..', import.meta.url));

test('the War of the Ring leads the scenario list, and the slices and the Ember War come after it', () => {
  assert.deepEqual(scenarios, ['war-of-the-ring', 'road-to-rivendell', 'helms-deep', 'rohan-and-the-ents', 'the-ember-war']);
});

test("the War of the Ring is served from its folder's scenario.json, and the others from a file of their own", () => {
  assert.equal(scenarioPath('war-of-the-ring'), '/data/scenarios/war-of-the-ring/scenario.json');
  assert.equal(scenarioPath('helms-deep'), '/data/scenarios/helms-deep.json');
  assert.equal(scenarioPath('the-ember-war'), '/data/scenarios/the-ember-war.json');
});

test('every scenario offered is where `npm run core` copies it from: data/ or a fixture laid out as data/ is', () => {
  const sources = [join(repo, 'data'), ...['road-to-rivendell', 'helms-deep', 'rohan-and-the-ents', 'the-ember-war'].map((f) => join(repo, 'tests', 'LotrTactics.Tests', 'Fixtures', f))];
  for (const id of scenarios) {
    const served = scenarioPath(id).split('/').filter(Boolean).slice(1);
    assert.ok(
      sources.some((source) => existsSync(join(source, ...served))),
      `${scenarioPath(id)} is in none of data/ and the fixtures`,
    );
  }
});
