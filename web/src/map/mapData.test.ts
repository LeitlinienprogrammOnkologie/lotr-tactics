import assert from 'node:assert/strict';
import { test } from 'node:test';
import { mapData } from './mapData.ts';

const routes = [{ id: 'ab', between: ['a', 'b'], travelDays: 2, terrain: 'road', danger: 0 }];

test("a map carries its regions, each place's region and which places are edge places", () => {
  const map = mapData(
    JSON.stringify({
      name: 'test',
      regions: [{ id: 'coast', name: 'the Coast' }, { id: 'sea', name: 'the Sea' }],
      places: [{ id: 'a', name: 'A', region: 'coast' }, { id: 'b', name: 'B', region: 'sea', edge: true }],
      routes,
    }),
    null,
  );

  assert.deepEqual(map.regions, [{ id: 'coast', name: 'the Coast' }, { id: 'sea', name: 'the Sea' }]);
  assert.deepEqual(map.places.map((p) => [p.id, p.region, p.edge]), [['a', 'coast', false], ['b', 'sea', true]]);
});

test('a map that declares no regions or edge places has none', () => {
  const map = mapData(JSON.stringify({ name: 'test', places: [{ id: 'a', name: 'A' }, { id: 'b', name: 'B' }], routes }), null);

  assert.deepEqual(map.regions, []);
  assert.deepEqual(map.places.map((p) => [p.id, p.region, p.edge]), [['a', null, false], ['b', null, false]]);
});
