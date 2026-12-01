// The map's geometry, as pure functions: where a token on a route stands, how the map fits the screen, a schematic
// layout for a map without positions, and which place names fit without overlapping.

/** A point in map coordinates: metres east and north, as the positions file gives them. */
export type Point = readonly [number, number];

/** How map coordinates become screen pixels: x · k + tx across, and −y · k + ty down, since north is up. */
export interface View {
  k: number;
  tx: number;
  ty: number;
}

export interface Bounds {
  minX: number;
  minY: number;
  maxX: number;
  maxY: number;
}

export const toScreen = (p: Point, view: View): Point => [p[0] * view.k + view.tx, -p[1] * view.k + view.ty];

export function boundsOf(points: Iterable<Point>): Bounds {
  let minX = Infinity;
  let minY = Infinity;
  let maxX = -Infinity;
  let maxY = -Infinity;
  for (const [x, y] of points) {
    minX = Math.min(minX, x);
    minY = Math.min(minY, y);
    maxX = Math.max(maxX, x);
    maxY = Math.max(maxY, y);
  }

  return { minX, minY, maxX, maxY };
}

/** The view that shows all of `bounds` centred in a `width` by `height` screen, `padding` pixels in from each edge. */
export function fit(bounds: Bounds, width: number, height: number, padding: number): View {
  const spanX = Math.max(bounds.maxX - bounds.minX, 1);
  const spanY = Math.max(bounds.maxY - bounds.minY, 1);
  const k = Math.min((width - 2 * padding) / spanX, (height - 2 * padding) / spanY);
  return {
    k,
    tx: width / 2 - ((bounds.minX + bounds.maxX) / 2) * k,
    ty: height / 2 + ((bounds.minY + bounds.maxY) / 2) * k,
  };
}

/** `view` zoomed by `factor` about the screen point `at`, which stays where it is. */
export const zoom = (view: View, factor: number, at: Point): View => ({
  k: view.k * factor,
  tx: at[0] - (at[0] - view.tx) * factor,
  ty: at[1] - (at[1] - view.ty) * factor,
});

const distance = (a: Point, b: Point) => Math.hypot(b[0] - a[0], b[1] - a[1]);

/** The point `fraction` of the way along the polyline `line` by length, from 0 at its start to 1 at its end. */
export function pointAlong(line: readonly Point[], fraction: number): Point {
  if (line.length === 1) {
    return line[0];
  }

  const lengths = line.slice(1).map((p, i) => distance(line[i], p));
  let left = Math.min(Math.max(fraction, 0), 1) * lengths.reduce((a, b) => a + b, 0);
  for (let i = 0; i < lengths.length; i++) {
    if (left <= lengths[i] || i === lengths.length - 1) {
      const t = lengths[i] === 0 ? 0 : Math.min(left / lengths[i], 1);
      const [a, b] = [line[i], line[i + 1]];
      return [a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t];
    }

    left -= lengths[i];
  }

  return line[line.length - 1];
}

/** A route's line, which runs from its first place to its second, turned to run from `from` if `from` is its second place. */
export const lineFrom = (line: readonly Point[], between: readonly [string, string], from: string): readonly Point[] =>
  from === between[1] && from !== between[0] ? [...line].reverse() : line;

/**
 * A layout for a map without positions: each place placed so that the straight distances between places come close to
 * the travel days between them by the shortest way (stress majorization). The same map always gives the same layout.
 * Places no route reaches stand apart, in a row below the rest.
 */
export function schematicLayout(
  places: readonly string[],
  routes: readonly { between: readonly [string, string]; travelDays: number }[],
): Map<string, Point> {
  const n = places.length;
  const index = new Map(places.map((p, i) => [p, i]));
  const days = places.map((_, i) => places.map((__, j) => (i === j ? 0 : Infinity)));
  for (const { between, travelDays } of routes) {
    const [a, b] = between.map((p) => index.get(p));
    if (a !== undefined && b !== undefined) {
      const d = Math.max(travelDays, 0.1);
      days[a][b] = days[b][a] = Math.min(days[a][b], d);
    }
  }

  for (let via = 0; via < n; via++) {
    for (let i = 0; i < n; i++) {
      for (let j = 0; j < n; j++) {
        days[i][j] = Math.min(days[i][j], days[i][via] + days[via][j]);
      }
    }
  }

  const reached = (i: number) => days[i].some((d, j) => j !== i && Number.isFinite(d));
  const longest = Math.max(1, ...days.flat().filter(Number.isFinite));
  // Start on a circle, in the map's order, so the layout is the same every time.
  const at: [number, number][] = places.map((_, i) => [Math.cos((2 * Math.PI * i) / n) * longest, Math.sin((2 * Math.PI * i) / n) * longest]);
  for (let iteration = 0; iteration < 300; iteration++) {
    for (let i = 0; i < n; i++) {
      let x = 0;
      let y = 0;
      let weights = 0;
      for (let j = 0; j < n; j++) {
        const d = days[i][j];
        if (j === i || !Number.isFinite(d)) {
          continue;
        }

        const w = 1 / (d * d);
        const now = Math.max(distance(at[i], at[j]), 1e-9);
        x += w * (at[j][0] + (d * (at[i][0] - at[j][0])) / now);
        y += w * (at[j][1] + (d * (at[i][1] - at[j][1])) / now);
        weights += w;
      }

      if (weights > 0) {
        at[i] = [x / weights, y / weights];
      }
    }
  }

  const laidOut = places.map((_, i) => i).filter(reached);
  const below = laidOut.length > 0 ? Math.min(...laidOut.map((i) => at[i][1])) - longest / 4 : 0;
  let column = 0;
  return new Map(
    places.map((p, i) => [p, reached(i) ? ([at[i][0], at[i][1]] as Point) : ([column++ * (longest / 4), below] as Point)]),
  );
}

/** Screen offsets for `count` tokens around a place, on a ring `radius` pixels out, starting below it. */
export function ring(count: number, radius: number): Point[] {
  if (count === 1) {
    return [[0, radius]];
  }

  return Array.from({ length: count }, (_, i) => {
    const angle = Math.PI / 2 + (2 * Math.PI * i) / count;
    return [Math.cos(angle) * radius, Math.sin(angle) * radius] as Point;
  });
}

/** A label to place: its id, where its box starts, and its size, all in screen pixels. */
export interface LabelBox {
  id: string;
  x: number;
  y: number;
  width: number;
  height: number;
}

/** The ids of the labels that fit, taken in the order given (most important first), leaving out any that would overlap one already taken. */
export function declutter(labels: readonly LabelBox[]): Set<string> {
  const taken: LabelBox[] = [];
  for (const label of labels) {
    const overlaps = taken.some(
      (t) => label.x < t.x + t.width && t.x < label.x + label.width && label.y < t.y + t.height && t.y < label.y + label.height,
    );
    if (!overlaps) {
      taken.push(label);
    }
  }

  return new Set(taken.map((t) => t.id));
}

/**
 * The part of the polyline `line` from the fraction `from` of the way along it to the fraction `to`, by length, with the
 * corners in between. Turned round when `to` is before `from`.
 */
export function subLine(line: readonly Point[], from: number, to: number): Point[] {
  if (to < from) {
    return subLine(line, to, from).reverse();
  }

  if (line.length === 1) {
    return [line[0]];
  }

  const lengths = line.slice(1).map((p, i) => distance(line[i], p));
  const total = lengths.reduce((a, b) => a + b, 0);
  const [start, end] = [Math.min(Math.max(from, 0), 1) * total, Math.min(Math.max(to, 0), 1) * total];
  const points: Point[] = [pointAlong(line, from)];
  let walked = 0;
  for (let i = 0; i < lengths.length - 1; i++) {
    walked += lengths[i];
    if (walked > start && walked < end) {
      points.push(line[i + 1]);
    }
  }

  points.push(pointAlong(line, to));
  return points;
}

/** The point `t` of the way from `a` to `b`. */
export const lerp = (a: Point, b: Point, t: number): Point => [a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t];
