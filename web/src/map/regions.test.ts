import assert from 'node:assert/strict';
import { test } from 'node:test';
import type { MapData, MapPlace } from './mapData.ts';
import { regionLabels, showsRegions } from './regions.ts';

const place = (id: string, region: string | null, at: [number, number]): MapPlace => ({ id, name: id, description: null, region, edge: false, at });

const map = (regions: MapData['regions'], places: MapPlace[]): MapData => ({ name: 'test', regions, places, routes: [], rivers: [], geographic: true });

test("a region's name stands amid its places, the region with the most places first", () => {
  const labels = regionLabels(
    map(
      [
        { id: 'coast', name: 'the Coast' },
        { id: 'hills', name: 'the Hills' },
        { id: 'waste', name: 'the Empty Waste' },
      ],
      [place('a', 'coast', [0, 0]), place('b', 'hills', [10, 10]), place('c', 'hills', [30, 20]), place('d', 'hills', [20, 30]), place('e', null, [99, 99])],
    ),
  );

  // The Hills' three places, then the Coast's one; the Waste has no place, so nothing to stand amid.
  assert.deepEqual(labels, [
    { id: 'hills', name: 'the Hills', at: [20, 20] },
    { id: 'coast', name: 'the Coast', at: [0, 0] },
  ]);
});

test('a map without regions names none', () => {
  assert.deepEqual(regionLabels(map([], [place('a', null, [0, 0])])), []);
});

test('region names show while the map is zoomed out, at less than twice the zoom that shows it whole', () => {
  assert.equal(showsRegions(1, 1), true);
  assert.equal(showsRegions(1.99, 1), true);
  assert.equal(showsRegions(2, 1), false);
  assert.equal(showsRegions(5, 1), false);
  // Zoomed out further than the whole map.
  assert.equal(showsRegions(0.5, 1), true);
});
