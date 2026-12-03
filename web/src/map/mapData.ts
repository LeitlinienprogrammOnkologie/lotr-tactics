// What the map draws, put together from the run's map file (places, routes, travel days: committed) and, when it is on
// this machine, the positions file the map import writes from the ME-GIS layers (coordinates, route lines, rivers:
// never committed, design §13). Without positions, the places are laid out schematically from the travel days.
import { schematicLayout, type Point } from './geometry.ts';

export interface MapData {
  name: string;
  /** The named groups of places the map declares, in its order; empty if it declares none. */
  regions: { id: string; name: string }[];
  places: MapPlace[];
  routes: MapRoute[];
  rivers: { name: string | null; line: Point[] }[];
  /** Whether the places stand where the map layers put them, or only where the schematic layout does. */
  geographic: boolean;
}

export interface MapPlace {
  id: string;
  name: string;
  /** What the place is, from the map file, or null if it gives none. */
  description: string | null;
  /** The id of the region the place belongs to, or null if the map declares none. */
  region: string | null;
  /** Whether the place stands for a land beyond the theatre, which no army can capture (design §5). */
  edge: boolean;
  at: Point;
}

export interface MapRoute {
  id: string;
  between: [string, string];
  /** The route's line, from its first place to its second. */
  line: Point[];
  terrain: string;
  travelDays: number;
}

/** A map file, served under /data/maps/, as the core reads it. */
interface MapFile {
  name: string;
  regions?: { id: string; name: string }[];
  places: { id: string; name: string; region?: string; edge?: boolean; description?: string }[];
  routes: { id: string; between: [string, string]; travelDays: number; terrain: string }[];
}

/** A positions file in data/gis/positions/, as the map import writes it. */
export interface PositionsFile {
  places: { id: string; at: [number, number] }[];
  routes: { id: string; line: [number, number][] }[];
  rivers?: { name?: string; line: [number, number][] }[];
}

/** Puts the map together from the map file's text and, if there is one, its positions file. */
export function mapData(mapJson: string, positions: PositionsFile | null): MapData {
  const map = JSON.parse(mapJson) as MapFile;
  const placed = positions === null ? null : new Map(positions.places.map((p) => [p.id, p.at as Point]));
  const traced = positions === null ? null : new Map(positions.routes.map((r) => [r.id, r.line as Point[]]));
  const geographic = placed !== null && map.places.every((p) => placed.has(p.id));
  const at = geographic ? placed! : schematicLayout(map.places.map((p) => p.id), map.routes);

  return {
    name: map.name,
    regions: map.regions ?? [],
    places: map.places.map((p) => ({
      id: p.id,
      name: p.name,
      description: p.description ?? null,
      region: p.region ?? null,
      edge: p.edge ?? false,
      at: at.get(p.id)!,
    })),
    routes: map.routes.map((r) => ({
      id: r.id,
      between: r.between,
      line: (geographic ? traced!.get(r.id) : undefined) ?? [at.get(r.between[0])!, at.get(r.between[1])!],
      terrain: r.terrain,
      travelDays: r.travelDays,
    })),
    rivers: geographic ? (positions!.rivers ?? []).map((r) => ({ name: r.name ?? null, line: r.line })) : [],
    geographic,
  };
}

/**
 * Reads the positions file for the map at `mapPath` (such as "/data/maps/westfold.json"), which `npm run core` copies
 * to /gis/positions/ under the same name when the map import has written it. Null if there is none.
 */
export async function readPositions(mapPath: string): Promise<PositionsFile | null> {
  const name = mapPath.slice(mapPath.lastIndexOf('/') + 1);
  try {
    const response = await fetch(`/gis/positions/${name}`);
    if (!response.ok || !(response.headers.get('content-type') ?? '').includes('json')) {
      return null;
    }

    return (await response.json()) as PositionsFile;
  } catch {
    return null;
  }
}
