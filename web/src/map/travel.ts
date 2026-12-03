// Travel on the map, as pure functions: where a position stands, the way a token went from one day's position to the
// next (so it can glide along the routes and leave a trail), and how many travel days lie between two positions, which
// is how close a hunt is.
import { areHostile, NEUTRAL } from '../core/sides.ts';
import type { CompanySnapshot, PositionSnapshot, RunSnapshot, Side } from '../core/types.ts';
import { lineFrom, subLine, type Point } from './geometry.ts';
import type { MapData, MapRoute } from './mapData.ts';

/** The fraction of its route a token on it has travelled, from its `from` place. */
const fractionOf = (position: Extract<PositionSnapshot, { kind: 'onRoute' }>) =>
  position.routeDays === 0 ? 0 : position.daysTravelled / position.routeDays;

const routeOf = (map: MapData, id: string) => map.routes.find((r) => r.id === id);

/** The route between two places, either way round, if there is one. */
const routeBetween = (map: MapData, a: string, b: string) =>
  map.routes.find((r) => (r.between[0] === a && r.between[1] === b) || (r.between[0] === b && r.between[1] === a));

/** The route's line from `from`, between the fractions `f0` and `f1` of the way along it. */
const leg = (route: MapRoute, from: string, f0: number, f1: number) => subLine(lineFrom(route.line, route.between, from), f0, f1);

/**
 * Where `position` is on the map, and the place it is at (null on a route), or null if the map has no such place or
 * route: for a moment after a run of another scenario starts, the snapshot can come before its map.
 */
export function pointOf(position: PositionSnapshot, map: MapData): { at: Point; place: string | null } | null {
  if (position.kind === 'atPlace') {
    const place = map.places.find((p) => p.id === position.place);
    return place === undefined ? null : { at: place.at, place: place.id };
  }

  const route = routeOf(map, position.route);
  if (route === undefined) {
    return null;
  }

  return { at: leg(route, position.from, fractionOf(position), fractionOf(position))[0], place: null };
}

/**
 * The way a token went from `before` to `after`, a day apart, as a line along the routes it took: on along its route, to
 * the place at its end and onto the next route, or across one whole route between two places. A move it cannot trace
 * that way (one that crossed more than one place in a day, say) is a straight line. Null if either position is off
 * the map.
 */
export function pathBetween(before: PositionSnapshot, after: PositionSnapshot, map: MapData): Point[] | null {
  return trace(before, after, map)?.path ?? null;
}

/**
 * The places a token came to on its way from `before` to `after`, a day apart, in order: the end of the route it was
 * on, a place it crossed to, the place it stands at. A token often comes to a place and leaves it the same day, so
 * where it stands at the end of the day is not enough. The place it set out from is not one of them.
 */
export function placesPassed(before: PositionSnapshot, after: PositionSnapshot, map: MapData): string[] {
  return trace(before, after, map)?.places ?? [];
}

function trace(before: PositionSnapshot, after: PositionSnapshot, map: MapData): { path: Point[]; places: string[] } | null {
  const start = pointOf(before, map);
  const end = pointOf(after, map);
  if (start === null || end === null) {
    return null;
  }

  // Along one route, the same way round.
  if (before.kind === 'onRoute' && after.kind === 'onRoute' && before.route === after.route && before.from === after.from) {
    return { path: leg(routeOf(map, before.route)!, before.from, fractionOf(before), fractionOf(after)), places: [] };
  }

  const path: Point[] = [];
  const places: string[] = [];
  let reached: string;
  if (before.kind === 'onRoute') {
    path.push(...leg(routeOf(map, before.route)!, before.from, fractionOf(before), 1));
    reached = before.to;
    places.push(reached);
  } else {
    path.push(start.at);
    reached = before.place;
  }

  const toPlace = (place: string): boolean => {
    if (place === reached) {
      return true;
    }

    const route = routeBetween(map, reached, place);
    if (route === undefined) {
      return false;
    }

    path.push(...leg(route, reached, 0, 1));
    reached = place;
    places.push(place);
    return true;
  };

  // A move that cannot be traced is a straight line, which still came to the place it ends at or set out from.
  const straight = (place: string) => ({ path: [start.at, end.at], places: place === reached ? places : [...places, place] });
  if (after.kind === 'atPlace') {
    if (!toPlace(after.place)) {
      return straight(after.place);
    }
  } else {
    if (!toPlace(after.from)) {
      return straight(after.from);
    }

    path.push(...leg(routeOf(map, after.route)!, after.from, 0, fractionOf(after)));
  }

  return { path, places };
}

/** The places a position can reach first, each with the travel days to it: its place, or both ends of its route. */
function exits(position: PositionSnapshot): [string, number][] {
  return position.kind === 'atPlace'
    ? [[position.place, 0]]
    : [
        [position.from, position.daysTravelled],
        [position.to, position.routeDays - position.daysTravelled],
      ];
}

/** The travel days from `position` to every place it can reach, by the shortest way along the routes (Dijkstra). */
export function daysToPlaces(position: PositionSnapshot, map: MapData): Map<string, number> {
  const days = new Map<string, number>();
  for (const [place, d] of exits(position)) {
    days.set(place, Math.min(days.get(place) ?? Infinity, d));
  }

  const done = new Set<string>();
  while (true) {
    let next: string | null = null;
    for (const [place, d] of days) {
      if (!done.has(place) && (next === null || d < days.get(next)!)) {
        next = place;
      }
    }

    if (next === null) {
      return days;
    }

    done.add(next);
    for (const route of map.routes) {
      const other = route.between[0] === next ? route.between[1] : route.between[1] === next ? route.between[0] : null;
      if (other !== null && days.get(next)! + route.travelDays < (days.get(other) ?? Infinity)) {
        days.set(other, days.get(next)! + route.travelDays);
      }
    }
  }
}

/** The travel days between two positions by the shortest way along the routes: Infinity if none joins them. */
export function daysBetween(a: PositionSnapshot, b: PositionSnapshot, map: MapData): number {
  const fromA = daysToPlaces(a, map);
  let best = Math.min(...exits(b).map(([place, d]) => (fromA.get(place) ?? Infinity) + d));
  if (a.kind === 'onRoute' && b.kind === 'onRoute' && a.route === b.route) {
    const aAlong = a.from === b.from ? a.daysTravelled : a.routeDays - a.daysTravelled;
    best = Math.min(best, Math.abs(aAlong - b.daysTravelled));
  }

  return best;
}

/** Travel days for people to read: to the half day, "upon them" when under half a day. */
export function daysText(days: number, near = 'upon them'): string {
  const halves = Math.round(days * 2) / 2;
  return halves < 0.5 ? near : `${halves} ${halves === 1 ? 'day' : 'days'}`;
}

/** The side a company is on: that of its first member still in play, or neutral if none is or they are in no faction. */
export function sideOfCompany(company: CompanySnapshot, snapshot: RunSnapshot): Side {
  const sides = new Map(snapshot.factions.map((f) => [f.id, f.side]));
  for (const id of company.members) {
    const character = snapshot.characters.find((c) => c.id === id);
    if (character !== undefined && (character.state === 'active' || character.state === 'corrupted')) {
      return character.faction === null ? NEUTRAL : (sides.get(character.faction) ?? NEUTRAL);
    }
  }

  return NEUTRAL;
}

/** A company or army of a side hostile to the company's, and how many travel days away it is. */
export interface Foe {
  kind: 'company' | 'army';
  id: string;
  name: string;
  days: number;
  position: PositionSnapshot;
}

/**
 * The nearest company or army to `company` of a side hostile to its own now, by travel days, or null if none can reach
 * it. A neutral company has no foes.
 */
export function nearestFoe(company: CompanySnapshot, snapshot: RunSnapshot, map: MapData): Foe | null {
  const side = sideOfCompany(company, snapshot);
  const hostile = (other: Side) => areHostile(snapshot, side, other);
  const sides = new Map(snapshot.factions.map((f) => [f.id, f.side]));
  const candidates: Omit<Foe, 'days'>[] = [
    ...snapshot.companies
      .filter((c) => c.id !== company.id && c.members.length > 0 && hostile(sideOfCompany(c, snapshot)))
      .map((c) => ({ kind: 'company' as const, id: c.id, name: c.name, position: c.position })),
    ...snapshot.armies
      .filter((a) => hostile(sides.get(a.faction) ?? NEUTRAL))
      .map((a) => ({ kind: 'army' as const, id: a.id, name: a.name, position: a.position })),
  ];

  let best: Foe | null = null;
  for (const candidate of candidates) {
    const days = daysBetween(company.position, candidate.position, map);
    if (Number.isFinite(days) && (best === null || days < best.days)) {
      best = { ...candidate, days };
    }
  }

  return best;
}

/**
 * The company the viewer follows unless the person picks another: the biggest company on the first side the scenario
 * declares, or the biggest of all if none is on it. Null if there are no companies with members.
 */
export function defaultFocus(snapshot: RunSnapshot): string | null {
  const companies = snapshot.companies.filter((c) => c.members.length > 0);
  const first = snapshot.sides[0]?.id;
  const onFirst = companies.filter((c) => first !== undefined && sideOfCompany(c, snapshot) === first);
  const pool = onFirst.length > 0 ? onFirst : companies;
  return pool.reduce<CompanySnapshot | null>((best, c) => (best === null || c.members.length > best.members.length ? c : best), null)?.id ?? null;
}
