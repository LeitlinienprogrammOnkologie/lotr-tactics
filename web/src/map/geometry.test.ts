import assert from 'node:assert/strict';
import { test } from 'node:test';
import { declutter, fit, lineFrom, pointAlong, ring, schematicLayout, subLine, toScreen, zoom, type Point } from './geometry.ts';

const close = (actual: Point, expected: Point) =>
  assert.ok(Math.hypot(actual[0] - expected[0], actual[1] - expected[1]) < 1e-6, `${actual} is not ${expected}`);

test('a token on a route stands its fraction of the way along the line by length', () => {
  // 3 m east then 4 m north: 7 m in all.
  const line: Point[] = [[0, 0], [3, 0], [3, 4]];
  close(pointAlong(line, 0), [0, 0]);
  close(pointAlong(line, 3 / 7), [3, 0]);
  close(pointAlong(line, 5 / 7), [3, 2]);
  close(pointAlong(line, 1), [3, 4]);
  close(pointAlong(line, 1.5), [3, 4]);
  close(pointAlong(line, -1), [0, 0]);
});

test("a route's line is turned round for a token going from its second place", () => {
  const line: Point[] = [[0, 0], [10, 0]];
  assert.deepEqual(lineFrom(line, ['a', 'b'], 'a'), line);
  assert.deepEqual(lineFrom(line, ['a', 'b'], 'b'), [[10, 0], [0, 0]]);
});

test('the map fits the screen with north up, and zooming keeps the point under the cursor', () => {
  const view = fit({ minX: 0, minY: 0, maxX: 100, maxY: 50 }, 220, 220, 10);
  // 2 pixels a metre: 200 by 100 pixels, centred, so from y 60 down to y 160.
  close(toScreen([0, 50], view), [10, 60]);
  close(toScreen([100, 0], view), [210, 160]);

  const zoomed = zoom(view, 2, [60, 60]);
  const under = toScreen([((60 - view.tx) / view.k), -((60 - view.ty) / view.k)], zoomed);
  close(under, [60, 60]);
});

test('a schematic layout puts places as far apart as their travel days, the same every time', () => {
  const routes = [
    { between: ['a', 'b'] as const, travelDays: 3 },
    { between: ['b', 'c'] as const, travelDays: 4 },
    { between: ['a', 'c'] as const, travelDays: 5 },
  ];
  const layout = schematicLayout(['a', 'b', 'c', 'alone'], routes);
  const d = (p: string, q: string) => Math.hypot(layout.get(p)![0] - layout.get(q)![0], layout.get(p)![1] - layout.get(q)![1]);

  assert.ok(Math.abs(d('a', 'b') - 3) < 0.01, `a–b is ${d('a', 'b')}`);
  assert.ok(Math.abs(d('b', 'c') - 4) < 0.01, `b–c is ${d('b', 'c')}`);
  assert.ok(Math.abs(d('a', 'c') - 5) < 0.01, `a–c is ${d('a', 'c')}`);
  assert.ok(layout.get('alone')![1] < Math.min(layout.get('a')![1], layout.get('b')![1], layout.get('c')![1]));
  assert.deepEqual(schematicLayout(['a', 'b', 'c', 'alone'], routes), layout);
});

test('tokens around a place stand on a ring, the first below it', () => {
  close(ring(1, 10)[0], [0, 10]);
  const four = ring(4, 10);
  close(four[0], [0, 10]);
  close(four[2], [0, -10]);
});

test('labels that would overlap one taken before them are left out', () => {
  const shown = declutter([
    { id: 'hornburg', x: 0, y: 0, width: 50, height: 10 },
    { id: 'helms-deep', x: 40, y: 5, width: 50, height: 10 },
    { id: 'edoras', x: 200, y: 0, width: 40, height: 10 },
  ]);
  assert.deepEqual([...shown].sort(), ['edoras', 'hornburg']);
});

test('a part of a line keeps the corners inside it, and runs backwards when asked to', () => {
  const line: Point[] = [[0, 0], [3, 0], [3, 4]];
  const part = subLine(line, 1 / 7, 5 / 7);
  assert.equal(part.length, 3);
  close(part[0], [1, 0]);
  close(part[1], [3, 0]);
  close(part[2], [3, 2]);
  const back = subLine(line, 5 / 7, 1 / 7);
  close(back[0], [3, 2]);
  close(back[2], [1, 0]);
  assert.equal(subLine(line, 0.1, 0.2).length, 2);
});
