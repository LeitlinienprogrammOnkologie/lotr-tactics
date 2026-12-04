// The map's regions (design §5), named over the map while it is zoomed out, as atlases name lands rather than towns. A
// region is geography only: a name and the places in it, so its name stands amid its places.
import type { Point } from './geometry.ts';
import type { MapData } from './mapData.ts';

/** Region names show while the map is shown at less than this many times the zoom that shows it whole. */
export const REGION_ZOOM = 2;

/** A region's name and where it stands: amid its places, the mean of where they are. */
export interface RegionLabel {
  id: string;
  name: string;
  at: Point;
}

/**
 * The names of the map's regions, each amid its places, the region with the most places first, so that when names crowd
 * the larger regions keep theirs. A region with no places has nowhere to stand, and goes unnamed.
 */
export function regionLabels(map: MapData): RegionLabel[] {
  const labels = map.regions.map((region, order) => {
    const places = map.places.filter((p) => p.region === region.id);
    const at: Point = [places.reduce((sum, p) => sum + p.at[0], 0) / places.length, places.reduce((sum, p) => sum + p.at[1], 0) / places.length];
    return { label: { id: region.id, name: region.name, at }, count: places.length, order };
  });

  return labels
    .filter((l) => l.count > 0)
    .sort((a, b) => b.count - a.count || a.order - b.order)
    .map((l) => l.label);
}

/** Whether region names show at the zoom `k`, where `whole` is the zoom that shows the whole map. */
export const showsRegions = (k: number, whole: number): boolean => k < REGION_ZOOM * whole;
