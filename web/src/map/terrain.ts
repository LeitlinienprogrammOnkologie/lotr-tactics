// How the map draws a route: as the kind of way its terrain makes. A terrain's name is also a pace (design §5), so maps
// name many of them, riders' and walkers' among them, and the map draws each as one of a few ways: a road, wider for a
// highway and narrower for a lane, a track across open land, a pass over the mountains, a way underground, or one by
// river or sea. Each way has its own look in styles.css (`.way-<way>`).

/** The kinds of way a route is drawn as. */
export type Way = 'highway' | 'road' | 'lane' | 'open' | 'pass' | 'underground' | 'water';

const ways: Readonly<Record<string, Way>> = {
  highway: 'highway',
  road: 'road',
  lane: 'lane',
  fields: 'open',
  forest: 'open',
  downs: 'open',
  marsh: 'open',
  hills: 'open',
  plains: 'open',
  entwood: 'open',
  moor: 'open',
  waste: 'open',
  // The Ember War's.
  track: 'open',
  ash: 'open',
  pass: 'pass',
  mountain: 'pass',
  underground: 'underground',
  river: 'water',
  sea: 'water',
};

/** The terrains the page draws as a way of their own kind. */
export const drawnTerrains: ReadonlySet<string> = new Set(Object.keys(ways));

/** The way a route over `terrain` is drawn as: a track across open land for a terrain the page doesn't know. */
export const wayOf = (terrain: string): Way => ways[terrain] ?? 'open';
