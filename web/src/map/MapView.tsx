// The map (design §11): the place graph drawn over the rivers, with each place's owner, fortifications and any battle
// there, and the run's companies and armies as tokens that travel along the routes. A company is a cluster of its
// characters, each a circle that holds their icon when they have one (portraits.ts) and a placeholder until then.
//
// Watching a run: tokens glide along the routes they took through the whole of each day, leaving a trail, with a dashed
// arrow to where they are making for. The company the viewer follows is ringed, and while a foe is within a few days a
// red line joins them with the days between. With Follow on, the camera keeps that company in view, and its foe too
// when it is close; dragging or zooming the map hands the camera back to the person.
//
// Everything is drawn in screen pixels, so markers and names keep their size at any zoom. A frame loop moves the
// tokens and the camera; it draws only while something moves.
import { useEffect, useMemo, useRef, useState, type PointerEvent as ReactPointerEvent } from 'react';
import type { ArmySnapshot, CharacterSnapshot, CompanySnapshot, PositionSnapshot, RunSnapshot } from '../core/types.ts';
import { boundsOf, declutter, fit, lerp, lineFrom, pointAlong, ring, subLine, toScreen, zoom, type Point, type View } from './geometry.ts';
import type { MapData, MapRoute } from './mapData.ts';
import { initials } from './initials.ts';
import { portraits } from './portraits.ts';
import { factionColours, NO_FACTION } from './theme.ts';
import { daysText, pathBetween, pointOf, sideOfCompany, type Foe } from './travel.ts';
import { stateText } from '../watch/states.ts';

const CHARACTER_RADIUS = 13;
const PER_ROW = 4;
const ARMY_WIDTH = 46;
const ARMY_HEIGHT = 20;
/** A foe this many travel days away or nearer is joined to the followed company by a line, and framed with it. */
const PURSUIT_DAYS = 4;
/** How quickly the camera catches up with what it follows: the time it takes to close most of the way, in ms. */
const CAMERA_LAG_MS = 450;
/** How far in the camera may zoom when it follows, as a multiple of the zoom that shows the whole map. */
const MAX_FOLLOW_ZOOM = 5;

interface Token {
  kind: 'company' | 'army';
  id: string;
  key: string;
  position: PositionSnapshot;
  /** Where it stands on the map at the end of the day. */
  at: Point;
  /** The place it stands at, or null if it is on a route. */
  place: string | null;
  company?: CompanySnapshot;
  army?: ArmySnapshot;
}

/** The day being shown: the tokens before and after it, the way each went, and the trails of the days before. */
interface Motion {
  snapshot: RunSnapshot | null;
  map: MapData;
  before: Map<string, Token>;
  paths: Map<string, Point[]>;
  trails: Map<string, Point[]>;
  start: number;
  duration: number;
}

/** The camera as the world point at the centre of the screen and the zoom. */
interface Camera {
  cx: number;
  cy: number;
  k: number;
}

const viewOf = (camera: Camera, width: number, height: number): View => ({
  k: camera.k,
  tx: width / 2 - camera.cx * camera.k,
  ty: height / 2 + camera.cy * camera.k,
});

const cameraOf = (view: View, width: number, height: number): Camera => ({
  k: view.k,
  cx: (width / 2 - view.tx) / view.k,
  cy: (view.ty - height / 2) / view.k,
});

export interface MapViewProps {
  map: MapData;
  snapshot: RunSnapshot | null;
  /** How long tokens take to travel a day's way, in ms. */
  glideMs: number;
  /** The id of the company the viewer follows, or null. */
  focus: string | null;
  onFocus: (company: string) => void;
  /** Opens the card of the character whose circle the person clicked. */
  onCharacter: (character: string) => void;
  /** The id of the place the person picked, to show what it is, or null. */
  selectedPlace: string | null;
  onPlace: (place: string) => void;
  /** The followed company's nearest foe, if it has one. */
  foe: Foe | null;
  follow: boolean;
  onFollow: (follow: boolean) => void;
}

export function MapView({ map, snapshot, glideMs, focus, onFocus, onCharacter, selectedPlace, onPlace, foe, follow, onFollow }: MapViewProps) {
  const box = useRef<HTMLDivElement>(null);
  const svg = useRef<SVGSVGElement>(null);
  const [size, setSize] = useState<{ width: number; height: number } | null>(null);
  const [view, setView] = useState<View | null>(null);
  const [moving, setMoving] = useState(false);
  const [frame, setFrame] = useState(0);
  const drag = useRef<{ x: number; y: number } | null>(null);
  const camera = useRef<Camera | null>(null);
  const target = useRef<Camera | null>(null);
  const followed = useRef(follow);
  followed.current = follow;

  const bounds = useMemo(
    () => boundsOf([...map.places.map((p) => p.at), ...map.routes.flatMap((r) => r.line)]),
    [map],
  );
  const fitted = size === null ? null : fit(bounds, size.width, size.height, 60);

  useEffect(() => {
    const element = box.current;
    if (element === null) {
      return;
    }

    const observer = new ResizeObserver(([entry]) =>
      setSize({ width: entry.contentRect.width, height: entry.contentRect.height }),
    );
    observer.observe(element);
    return () => observer.disconnect();
  }, []);

  // A new map, or the first size the box gets, shows the whole map.
  useEffect(() => {
    setView(null);
    camera.current = null;
  }, [map]);

  // The day being shown. Worked out while drawing, not in an effect, so a new day's first frame already glides from
  // where the tokens stood rather than jumping to where they end up. Keyed by the snapshot, so drawing twice is harmless.
  const motion = useRef<Motion | null>(null);
  if (motion.current === null || motion.current.snapshot !== snapshot || motion.current.map !== map) {
    motion.current = nextMotion(motion.current, snapshot, map, glideMs);
  }

  const day = motion.current;

  // One frame loop for as long as the map is shown: it draws while tokens glide or the camera catches up.
  useEffect(() => {
    let id = 0;
    let last = performance.now();
    const loop = (now: number) => {
      const dt = Math.min(now - last, 100);
      last = now;
      const gliding = motion.current !== null && now < motion.current.start + motion.current.duration + 32;
      let panning = false;
      if (followed.current && camera.current !== null && target.current !== null) {
        const [from, to] = [camera.current, target.current];
        const a = 1 - Math.exp(-dt / CAMERA_LAG_MS);
        const k = Math.exp(Math.log(from.k) + (Math.log(to.k) - Math.log(from.k)) * a);
        camera.current = { cx: from.cx + (to.cx - from.cx) * a, cy: from.cy + (to.cy - from.cy) * a, k };
        panning = Math.abs(to.k / from.k - 1) > 0.002 || Math.hypot(to.cx - from.cx, to.cy - from.cy) * k > 0.5;
      }

      if (gliding || panning) {
        setFrame(now);
      }

      id = requestAnimationFrame(loop);
    };
    id = requestAnimationFrame(loop);
    return () => cancelAnimationFrame(id);
  }, []);

  // Turning Follow on starts the camera from what is shown now.
  const manual = view ?? fitted;
  useEffect(() => {
    if (follow && size !== null && manual !== null) {
      camera.current = cameraOf(manual, size.width, size.height);
      setFrame(performance.now());
    }
    // Only when Follow is turned on, or the map is resized: not every time what is shown changes.
  }, [follow, size]);

  const shown: View | null =
    size === null ? null : follow && camera.current !== null ? viewOf(camera.current, size.width, size.height) : manual;

  // Scrolling zooms about the cursor, and hands the camera back to the person. React listens to wheel events
  // passively, so this listens itself, to keep the page from scrolling too.
  const shownRef = useRef(shown);
  shownRef.current = shown;
  useEffect(() => {
    const element = svg.current;
    if (element === null) {
      return;
    }

    let settle: ReturnType<typeof setTimeout> | undefined;
    const onWheel = (event: WheelEvent) => {
      event.preventDefault();
      const current = shownRef.current;
      if (current === null) {
        return;
      }

      const rect = element.getBoundingClientRect();
      setMoving(true);
      clearTimeout(settle);
      settle = setTimeout(() => setMoving(false), 150);
      onFollow(false);
      setView((v) => zoom(followed.current ? current : (v ?? current), Math.exp(-event.deltaY * 0.0015), [event.clientX - rect.left, event.clientY - rect.top]));
    };
    element.addEventListener('wheel', onWheel, { passive: false });
    return () => {
      element.removeEventListener('wheel', onWheel);
      clearTimeout(settle);
    };
  }, [size, onFollow]);

  const onPointerDown = (event: ReactPointerEvent<SVGSVGElement>) => {
    if (event.button !== 0) {
      return;
    }

    event.currentTarget.setPointerCapture(event.pointerId);
    drag.current = { x: event.clientX, y: event.clientY };
  };
  const onPointerMove = (event: ReactPointerEvent<SVGSVGElement>) => {
    const from = drag.current;
    if (from === null || shown === null) {
      return;
    }

    if (!moving && Math.hypot(event.clientX - from.x, event.clientY - from.y) < 3) {
      return;
    }

    setMoving(true);
    if (follow) {
      onFollow(false);
    }

    drag.current = { x: event.clientX, y: event.clientY };
    const base = follow ? shown : (view ?? shown);
    setView({ ...base, tx: base.tx + event.clientX - from.x, ty: base.ty + event.clientY - from.y });
  };
  const onPointerUp = () => {
    drag.current = null;
    setMoving(false);
  };

  const colours = useMemo(() => factionColours(snapshot?.factions ?? []), [snapshot?.factions]);
  const tokens = useMemo(() => (snapshot === null ? [] : tokensOf(snapshot, map)), [snapshot, map]);
  const progress = Math.min(Math.max((frame - day.start) / day.duration, 0), 1);
  const worldNow = (key: string, fallback: Point) => {
    const path = day.paths.get(key);
    return path === undefined ? fallback : pointAlong(path, progress);
  };

  // Where the camera wants to be: on the followed company, with its foe in the frame too when it is close.
  if (size !== null && fitted !== null && snapshot !== null) {
    const focused = tokens.find((t) => t.kind === 'company' && t.id === focus);
    if (focused !== undefined) {
      const points = [worldNow(focused.key, focused.at)];
      if (foe !== null && foe.days <= PURSUIT_DAYS) {
        const foeToken = tokens.find((t) => t.kind === foe.kind && t.id === foe.id);
        if (foeToken !== undefined) {
          points.push(worldNow(foeToken.key, foeToken.at));
        }
      }

      const framed = fit(boundsOf(points), size.width, size.height, Math.min(size.width, size.height) * 0.28);
      const k = Math.min(Math.max(framed.k, fitted.k), fitted.k * MAX_FOLLOW_ZOOM);
      const b = boundsOf(points);
      target.current = { cx: (b.minX + b.maxX) / 2, cy: (b.minY + b.maxY) / 2, k };
      if (camera.current === null && follow) {
        camera.current = target.current;
      }
    }
  }

  return (
    <div className="map" ref={box}>
      {shown !== null && size !== null && (
        <svg
          ref={svg}
          width={size.width}
          height={size.height}
          className={moving ? 'moving' : undefined}
          onPointerDown={onPointerDown}
          onPointerMove={onPointerMove}
          onPointerUp={onPointerUp}
          onPointerCancel={onPointerUp}
          data-testid="map"
        >
          <defs>
            <marker id="arrowhead" viewBox="0 0 10 10" refX="8" refY="5" markerWidth="7" markerHeight="7" orient="auto-start-reverse">
              <path d="M0,0 L10,5 L0,10 z" className="arrowhead" />
            </marker>
          </defs>
          <rect className="ground" width={size.width} height={size.height} />
          <Rivers map={map} view={shown} />
          <Routes routes={map.routes} view={shown} />
          <Trails tokens={tokens} day={day} progress={progress} snapshot={snapshot} colours={colours} view={shown} focus={focus} />
          <Places map={map} snapshot={snapshot} colours={colours} view={shown} tokens={tokens} selected={selectedPlace} onPlace={onPlace} />
          <Heading tokens={tokens} day={day} progress={progress} map={map} snapshot={snapshot} colours={colours} view={shown} focus={focus} />
          <Pursuit tokens={tokens} worldNow={worldNow} focus={focus} foe={foe} view={shown} />
          <Tokens
            tokens={tokens}
            day={day}
            progress={progress}
            worldNow={worldNow}
            snapshot={snapshot}
            colours={colours}
            view={shown}
            focus={focus}
            onFocus={onFocus}
            onCharacter={onCharacter}
          />
        </svg>
      )}
      <div className="map-controls">
        <button
          type="button"
          aria-pressed={follow}
          className={follow ? 'on' : undefined}
          onClick={() => onFollow(!follow)}
          title="Keep the followed company in view, and its foe when it is close"
        >
          Follow
        </button>
        <button
          type="button"
          onClick={() => {
            onFollow(false);
            setView(null);
          }}
          title="Show the whole map"
        >
          Fit
        </button>
      </div>
      {!map.geographic && (
        <p className="map-note">
          A schematic map, laid out from travel days. For the real geography, fetch the map layers
          (tools/fetch-map-data.ps1), run the map import and `npm run core` again.
        </p>
      )}
      {snapshot !== null && <Legend snapshot={snapshot} colours={colours} />}
    </div>
  );
}

/** The day `snapshot` brings after the one `previous` showed: the way each token went, and the trails grown by it. */
function nextMotion(previous: Motion | null, snapshot: RunSnapshot | null, map: MapData, glideMs: number): Motion {
  const now = performance.now();
  const empty: Motion = { snapshot, map, before: new Map(), paths: new Map(), trails: new Map(), start: now, duration: 1 };
  if (snapshot === null) {
    return empty;
  }

  const tokens = tokensOf(snapshot, map);
  const before = previous?.snapshot ?? null;
  // A new run, a new map or a day that does not follow on: start afresh, with no trails.
  if (previous === null || before === null || previous.map !== map || snapshot.tick <= before.tick) {
    return { ...empty, before: new Map(tokens.map((t) => [t.key, t])) };
  }

  if (snapshot.tick === before.tick) {
    return { ...previous, snapshot };
  }

  const trails = new Map(previous.trails);
  for (const [key, path] of previous.paths) {
    trails.set(key, [...(trails.get(key) ?? []), ...path]);
  }

  const was = new Map(tokensOf(before, map).map((t) => [t.key, t]));
  const paths = new Map<string, Point[]>();
  for (const token of tokens) {
    const earlier = was.get(token.key);
    const path = earlier === undefined ? null : pathBetween(earlier.position, token.position, map);
    if (path !== null && path.length > 1) {
      paths.set(token.key, path);
    }
  }

  return { snapshot, map, before: was, paths, trails, start: now, duration: Math.max(glideMs, 1) };
}

const path = (line: readonly Point[], view: View) =>
  line.map((p, i) => {
    const [x, y] = toScreen(p, view);
    return `${i === 0 ? 'M' : 'L'}${x.toFixed(1)},${y.toFixed(1)}`;
  }).join('');

function Rivers({ map, view }: { map: MapData; view: View }) {
  return (
    <g className="rivers">
      {map.rivers.map((river, i) => (
        <path key={i} d={path(river.line, view)} className={river.name === null ? 'stream' : 'river'}>
          {river.name !== null && <title>{river.name}</title>}
        </path>
      ))}
    </g>
  );
}

function Routes({ routes, view }: { routes: MapRoute[]; view: View }) {
  return (
    <g className="routes">
      {routes.map((route) => (
        <path key={route.id} d={path(route.line, view)} className={`route terrain-${route.terrain}`}>
          <title>{`${route.terrain}, ${route.travelDays} days`}</title>
        </path>
      ))}
    </g>
  );
}

/** The colour a token is drawn in: its army's faction's, or its company's first member's. */
function colourOf(token: Token, snapshot: RunSnapshot, colours: Map<string, string>): string {
  if (token.kind === 'army') {
    return colours.get(token.army!.faction) ?? NO_FACTION;
  }

  const first = snapshot.characters.find((c) => c.id === token.company!.members[0]);
  return first?.faction == null ? NO_FACTION : (colours.get(first.faction) ?? NO_FACTION);
}

interface DayProps {
  tokens: Token[];
  day: Motion;
  progress: number;
  snapshot: RunSnapshot | null;
  colours: Map<string, string>;
  view: View;
  focus: string | null;
}

/** The way each company and army has come, in its colour: solid for the good side, dotted for the rest. */
function Trails({ tokens, day, progress, snapshot, colours, view, focus }: DayProps) {
  if (snapshot === null) {
    return null;
  }

  return (
    <g className="trails">
      {tokens.map((token) => {
        const today = day.paths.get(token.key);
        const line = [...(day.trails.get(token.key) ?? []), ...(today === undefined ? [] : subLine(today, 0, progress))];
        if (line.length < 2) {
          return null;
        }

        const good = token.kind === 'company' ? sideOfCompany(token.company!, snapshot) === 'good' : snapshot.factions.find((f) => f.id === token.army!.faction)?.side === 'good';
        const followed = token.kind === 'company' && token.id === focus;
        return (
          <path
            key={token.key}
            d={path(line, view)}
            className={`trail${good ? '' : ' hunting'}${followed ? ' followed' : ''}`}
            style={{ stroke: colourOf(token, snapshot, colours) }}
          />
        );
      })}
    </g>
  );
}

/** A dashed arrow from each token on a route to the place it is making for. */
function Heading({ tokens, day, progress, map, snapshot, colours, view, focus }: DayProps & { map: MapData }) {
  if (snapshot === null) {
    return null;
  }

  return (
    <g className="headings">
      {tokens.map((token) => {
        const position = token.position;
        if (position.kind !== 'onRoute') {
          return null;
        }

        const route = map.routes.find((r) => r.id === position.route);
        if (route === undefined) {
          return null;
        }

        const { from, daysTravelled, routeDays } = position;
        const ahead = subLine(lineFrom(route.line, route.between, from), routeDays === 0 ? 0 : daysTravelled / routeDays, 1);
        const today = day.paths.get(token.key);
        const line = today === undefined ? ahead : [...subLine(today, progress, 1), ...ahead];
        const followed = token.kind === 'company' && token.id === focus;
        return (
          <path
            key={token.key}
            d={path(line, view)}
            className={`heading${followed ? ' followed' : ''}`}
            style={{ stroke: colourOf(token, snapshot, colours) }}
            markerEnd="url(#arrowhead)"
          />
        );
      })}
    </g>
  );
}

/** A red line from the followed company to its foe while the foe is close, with the travel days between them. */
function Pursuit({
  tokens,
  worldNow,
  focus,
  foe,
  view,
}: {
  tokens: Token[];
  worldNow: (key: string, fallback: Point) => Point;
  focus: string | null;
  foe: Foe | null;
  view: View;
}) {
  if (foe === null || foe.days > PURSUIT_DAYS) {
    return null;
  }

  const hunted = tokens.find((t) => t.kind === 'company' && t.id === focus);
  const hunter = tokens.find((t) => t.kind === foe.kind && t.id === foe.id);
  if (hunted === undefined || hunter === undefined) {
    return null;
  }

  const a = toScreen(worldNow(hunted.key, hunted.at), view);
  const b = toScreen(worldNow(hunter.key, hunter.at), view);
  const [mx, my] = lerp(a, b, 0.5);
  return (
    <g className={`pursuit${foe.days <= 1 ? ' close' : ''}`} data-testid="pursuit">
      <line x1={a[0]} y1={a[1]} x2={b[0]} y2={b[1]} />
      <text x={mx} y={my - 6}>
        {daysText(foe.days)}
      </text>
    </g>
  );
}

/** The places where armies of opposite sides stand: a battle is fought there. */
function battlePlaces(snapshot: RunSnapshot): Set<string> {
  const sides = new Map(snapshot.factions.map((f) => [f.id, f.side]));
  const at = new Map<string, Set<string>>();
  for (const army of snapshot.armies) {
    if (army.position.kind === 'atPlace') {
      const here = at.get(army.position.place) ?? new Set<string>();
      here.add(sides.get(army.faction) ?? 'neutral');
      at.set(army.position.place, here);
    }
  }

  return new Set([...at].filter(([, here]) => here.has('good') && here.has('evil')).map(([place]) => place));
}

function Places({
  map,
  snapshot,
  colours,
  view,
  tokens,
  selected,
  onPlace,
}: {
  map: MapData;
  snapshot: RunSnapshot | null;
  colours: Map<string, string>;
  view: View;
  tokens: Token[];
  selected: string | null;
  onPlace: (place: string) => void;
}) {
  const states = new Map(snapshot?.places.map((p) => [p.id, p]) ?? []);
  const battles = snapshot === null ? new Set<string>() : battlePlaces(snapshot);
  const occupied = new Set(tokens.map((t) => t.place));
  const headed = new Set(tokens.flatMap((t) => (t.position.kind === 'onRoute' ? [t.position.to] : [])));
  // Names of fortified places and places with tokens first, so they are the ones that show when names crowd.
  const weight = (id: string) =>
    (states.get(id)?.fortifications ?? 0) * 2 + (occupied.has(id) ? 3 : 0) + (headed.has(id) ? 2 : 0) + (battles.has(id) ? 10 : 0);
  const byWeight = [...map.places].sort((a, b) => weight(b.id) - weight(a.id));
  const named = declutter(
    byWeight.map((p) => {
      const [x, y] = toScreen(p.at, view);
      return { id: p.id, x: x + 8, y: y - 20, width: p.name.length * 7 + 4, height: 15 };
    }),
  );

  return (
    <g className="places">
      {map.places.map((place) => {
        const [x, y] = toScreen(place.at, view);
        const state = states.get(place.id);
        const owner = state?.owner ?? null;
        const fortified = (state?.fortifications ?? 0) > 0;
        const colour = owner === null ? NO_FACTION : (colours.get(owner) ?? NO_FACTION);
        const title = [
          place.name,
          owner === null ? 'held by no one' : `held by ${snapshot?.factions.find((f) => f.id === owner)?.name ?? owner}`,
          fortified ? `fortifications ${state!.fortifications}` : null,
          battles.has(place.id) ? 'a battle is fought here' : null,
        ].filter((s) => s !== null).join(', ') + (place.description === null ? '' : `

${place.description}`);
        return (
          <g
            key={place.id}
            data-place={place.id}
            className={place.id === selected ? 'selected' : undefined}
            onPointerDown={(event) => {
              event.stopPropagation();
              onPlace(place.id);
            }}
          >
            <title>{title}</title>
            {battles.has(place.id) && <circle className="battle" cx={x} cy={y} r={30} />}
            {place.id === selected && <circle className="place-selected" cx={x} cy={y} r={13} />}
            <circle className="place-hit" cx={x} cy={y} r={12} />
            {fortified ? (
              <rect
                className="place fortified"
                x={x - 5 - state!.fortifications}
                y={y - 5 - state!.fortifications}
                width={10 + 2 * state!.fortifications}
                height={10 + 2 * state!.fortifications}
                style={{ stroke: colour }}
              />
            ) : (
              <circle className="place" cx={x} cy={y} r={5} style={{ stroke: colour }} />
            )}
            {named.has(place.id) && (
              <text className={`place-name${headed.has(place.id) ? ' headed' : ''}`} x={x + 9} y={y - 9}>
                {place.name}
              </text>
            )}
          </g>
        );
      })}
    </g>
  );
}

function tokensOf(snapshot: RunSnapshot, map: MapData): Token[] {
  const tokens: Token[] = [];
  for (const army of snapshot.armies) {
    const where = pointOf(army.position, map);
    if (where !== null) {
      tokens.push({ kind: 'army', id: army.id, key: `army:${army.id}`, position: army.position, ...where, army });
    }
  }

  for (const company of snapshot.companies) {
    const where = company.members.length > 0 ? pointOf(company.position, map) : null;
    if (where !== null) {
      tokens.push({ kind: 'company', id: company.id, key: `company:${company.id}`, position: company.position, ...where, company });
    }
  }

  return tokens;
}

/** How big a token is on screen: its width and height in pixels. */
function sizeOf(token: Token): [number, number] {
  if (token.kind === 'army') {
    return [ARMY_WIDTH, ARMY_HEIGHT + 6];
  }

  const n = token.company!.members.length;
  const columns = Math.min(n, PER_ROW);
  const rows = Math.ceil(n / PER_ROW);
  return [columns * (2 * CHARACTER_RADIUS + 3), rows * (2 * CHARACTER_RADIUS + 3)];
}

/**
 * Each token's screen offset from the point it stands at: those at one place spread on a ring around it, and those
 * on routes that stand within a few pixels of each other share a ring too.
 */
function offsets(tokens: { token: Token; screen: Point; place: string | null }[]): Map<string, Point> {
  const placed = new Map<string, Point>();
  const groups = new Map<string, Token[]>();
  for (const { token, screen, place } of tokens) {
    const key = place ?? `${Math.round(screen[0] / 12)},${Math.round(screen[1] / 12)}`;
    groups.set(key, [...(groups.get(key) ?? []), token]);
  }

  for (const group of groups.values()) {
    const biggest = Math.max(...group.map((t) => Math.max(...sizeOf(t))));
    const radius = group.length === 1 ? biggest / 2 + 12 : biggest / 2 + 20 + 4 * group.length;
    const around = ring(group.length, radius);
    group.forEach((token, i) => placed.set(token.key, around[i]));
  }

  return placed;
}

function Tokens({
  tokens,
  day,
  progress,
  worldNow,
  snapshot,
  colours,
  view,
  focus,
  onFocus,
  onCharacter,
}: DayProps & { worldNow: (key: string, fallback: Point) => Point; onFocus: (company: string) => void; onCharacter: (character: string) => void }) {
  if (snapshot === null) {
    return null;
  }

  const characters = new Map(snapshot.characters.map((c) => [c.id, c]));
  const factions = new Map(snapshot.factions.map((f) => [f.id, f.name]));
  // Where each token stands now, part way along its day's way, and how far off that point it is drawn: between where
  // the ring around its place put it before the day and where it puts it after.
  const now = tokens.map((token) => {
    const at = worldNow(token.key, token.at);
    return { token, at, screen: toScreen(at, view), place: progress >= 1 || !day.paths.has(token.key) ? token.place : null };
  });
  const after = offsets(now);
  const before = offsets(
    [...day.before.values()]
      .filter((t) => tokens.some((n) => n.key === t.key))
      .map((t) => ({ token: t, screen: toScreen(t.at, view), place: t.place })),
  );

  return (
    <g className="tokens">
      {now.map(({ token, screen }) => {
        const end = after.get(token.key)!;
        const start = day.paths.has(token.key) ? (before.get(token.key) ?? end) : end;
        const [ox, oy] = lerp(start, end, Math.min(progress * 3, 1));
        const [x, y] = [screen[0] + ox, screen[1] + oy];
        const followed = token.kind === 'company' && token.id === focus;
        return (
          <g key={token.key} className={followed ? 'followed' : undefined}>
            <line className="tether" x1={screen[0]} y1={screen[1]} x2={x} y2={y} />
            <circle className="here" cx={screen[0]} cy={screen[1]} r={3} />
            <g
              className="token"
              style={{ transform: `translate(${x.toFixed(1)}px, ${y.toFixed(1)}px)` }}
              data-token={token.id}
              onPointerDown={(event) => {
                if (token.kind === 'company') {
                  event.stopPropagation();
                  onFocus(token.id);
                  const character = (event.target as Element).closest('[data-character]')?.getAttribute('data-character');
                  if (character != null) {
                    onCharacter(character);
                  }
                }
              }}
            >
              {token.kind === 'army' ? (
                <ArmyToken army={token.army!} colour={colours.get(token.army!.faction) ?? NO_FACTION} faction={factions.get(token.army!.faction)} />
              ) : (
                <CompanyToken company={token.company!} snapshot={snapshot} characters={characters} colours={colours} factions={factions} followed={followed} />
              )}
            </g>
          </g>
        );
      })}
    </g>
  );
}

const thousands = (n: number) => (n >= 1000 ? `${(n / 1000).toFixed(n >= 10000 ? 0 : 1)}k` : `${n}`);

function ArmyToken({ army, colour, faction }: { army: ArmySnapshot; colour: string; faction: string | undefined }) {
  const morale = Math.max(0, Math.min(army.morale, 100)) / 100;
  return (
    <g className="army" data-army={army.id}>
      <title>{`${army.name} (${faction ?? army.faction}): strength ${army.strength}, morale ${Math.round(army.morale)}`}</title>
      <path
        className="banner"
        d={`M${-ARMY_WIDTH / 2},${-ARMY_HEIGHT / 2} h${ARMY_WIDTH} v${ARMY_HEIGHT} l${-ARMY_WIDTH / 2},${-5} l${-ARMY_WIDTH / 2},${5} z`}
        style={{ fill: colour }}
      />
      <text className="strength" y={1}>
        {thousands(army.strength)}
      </text>
      <rect className="morale-track" x={-ARMY_WIDTH / 2} y={ARMY_HEIGHT / 2 + 2} width={ARMY_WIDTH} height={3} />
      <rect className="morale" x={-ARMY_WIDTH / 2} y={ARMY_HEIGHT / 2 + 2} width={ARMY_WIDTH * morale} height={3} />
    </g>
  );
}

function CompanyToken({
  company,
  snapshot,
  characters,
  colours,
  factions,
  followed,
}: {
  company: CompanySnapshot;
  snapshot: RunSnapshot;
  characters: Map<string, CharacterSnapshot>;
  colours: Map<string, string>;
  factions: Map<string, string>;
  followed: boolean;
}) {
  const n = company.members.length;
  const step = 2 * CHARACTER_RADIUS + 3;
  const columns = Math.min(n, PER_ROW);
  const rows = Math.ceil(n / PER_ROW);
  return (
    <g className="company" data-company={company.id}>
      <title>{`${company.name}${followed ? ' (followed)' : ': click to follow'}`}</title>
      {(n > 1 || followed) && (
        <rect
          className={`company-frame${followed ? ' followed' : ''}`}
          x={(-columns * step) / 2 - 2}
          y={(-rows * step) / 2 - 2}
          width={columns * step + 4}
          height={rows * step + 4}
          rx={CHARACTER_RADIUS + 3}
        />
      )}
      {company.members.map((id, i) => {
        const character = characters.get(id);
        const row = Math.floor(i / PER_ROW);
        const inRow = Math.min(PER_ROW, n - row * PER_ROW);
        const cx = (i % PER_ROW) * step - ((inRow - 1) * step) / 2;
        const cy = row * step - ((rows - 1) * step) / 2;
        return (
          <CharacterToken
            key={id}
            id={id}
            character={character}
            stateWords={character === undefined ? '' : stateText(character, snapshot)}
            x={cx}
            y={cy}
            colour={character?.faction == null ? NO_FACTION : (colours.get(character.faction) ?? NO_FACTION)}
            faction={character?.faction == null ? undefined : factions.get(character.faction)}
          />
        );
      })}
    </g>
  );
}

/** A character's circle: their icon if they have one (portraits.ts), otherwise a placeholder with their initials. */
function CharacterToken({
  id,
  character,
  stateWords,
  x,
  y,
  colour,
  faction,
}: {
  id: string;
  character: CharacterSnapshot | undefined;
  /** Their state in words (states.ts), such as who dominates them. */
  stateWords: string;
  x: number;
  y: number;
  colour: string;
  faction: string | undefined;
}) {
  const name = character?.name ?? id;
  const state = character?.state ?? 'active';
  const portrait = portraits[id];
  const clip = `portrait-${id}`;
  const title = character === undefined
    ? name
    : `${name}${faction === undefined ? '' : ` (${faction})`}: ${stateWords}, will ${Math.round(character.will)}, hope ${Math.round(character.hope)}. Click for their card`;
  return (
    <g className={`character state-${state}`} transform={`translate(${x}, ${y})`} data-character={id}>
      <title>{title}</title>
      {portrait === undefined ? (
        <>
          <circle className="portrait-placeholder" r={CHARACTER_RADIUS} style={{ fill: colour }} />
          <text className="initials" y={0.5}>
            {initials(name)}
          </text>
        </>
      ) : (
        <>
          <clipPath id={clip}>
            <circle r={CHARACTER_RADIUS} />
          </clipPath>
          <image
            href={portrait}
            x={-CHARACTER_RADIUS}
            y={-CHARACTER_RADIUS}
            width={2 * CHARACTER_RADIUS}
            height={2 * CHARACTER_RADIUS}
            clipPath={`url(#${clip})`}
            preserveAspectRatio="xMidYMid slice"
          />
        </>
      )}
      <circle className="portrait-ring" r={CHARACTER_RADIUS} style={{ stroke: colour }} />
      {state === 'killed' && <path className="killed-mark" d={`M${-7},${-7} L7,7 M7,${-7} L${-7},7`} />}
    </g>
  );
}

function Legend({ snapshot, colours }: { snapshot: RunSnapshot; colours: Map<string, string> }) {
  return (
    <ul className="legend" aria-label="Factions">
      {snapshot.factions.map((f) => (
        <li key={f.id}>
          <span className="swatch" style={{ background: colours.get(f.id) }} />
          {f.name}
          <span className="side">{f.side === 'neutral' ? '' : ` · ${f.side}`}</span>
        </li>
      ))}
    </ul>
  );
}
