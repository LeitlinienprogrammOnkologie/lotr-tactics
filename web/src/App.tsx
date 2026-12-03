// The viewer's page: start a run of a slice scenario and watch it play, on the map, in its chronicle, in the faction
// panel and in Fate's panel, where Fate can place or withdraw while it plays. The core runs in a Web Worker (ADR-0004).
//
// The page keeps the clock (watch/pacing.ts): it asks the worker for one day at a time and holds on each as long as it
// deserves, longer for a sighting, longer still for a turning point, and longer while a foe is close or the coming days
// hold a turning point. A turning point lays a card over the map; with "Stop at turning points" on, the clock stops
// there until Continue, and it stops the day before an anchor rolls too, so Fate can shift it while it still counts.
// Once the run has ended the page offers to play on (watch/ending.ts), and asks for the days after it only then.
import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import { scenarios, type Ahead, type Request, type Response, type ScenarioId } from './core/protocol.ts';
import type { ChronicleEntry, RunSnapshot } from './core/types.ts';
import { MapView } from './map/MapView.tsx';
import { mapData, readPositions, type MapData } from './map/mapData.ts';
import { defaultFocus, nearestFoe, placesPassed } from './map/travel.ts';
import { CardView, endingOf, PlaceCard, Summary, type Card } from './watch/Cards.tsx';
import { Cast, CharacterCard } from './watch/CharacterCard.tsx';
import { Chronicle, type Detail } from './watch/Chronicle.tsx';
import { FactionPanel } from './watch/FactionPanel.tsx';
import { FatePanel } from './watch/FatePanel.tsx';
import { Hud } from './watch/Hud.tsx';
import { cardsOf, nextRequest, offersToPlayOn, statusText } from './watch/ending.ts';
import { beatOf, glideMs, holdMs, momentOf, speeds, stopsFor, type Severity } from './watch/pacing.ts';

const nothingAhead: Ahead = { rolls: [], severity: 0 };

const nextSeed = (seed: string) => {
  try {
    return (BigInt(seed.trim()) + 1n).toString();
  } catch {
    return '1';
  }
};

export function App() {
  const worker = useRef<Worker | null>(null);
  const [ready, setReady] = useState(false);
  const [scenario, setScenario] = useState<ScenarioId>('road-to-rivendell');
  const [seed, setSeed] = useState('1');
  const [snapshot, setSnapshot] = useState<RunSnapshot | null>(null);
  const [chronicle, setChronicle] = useState<ChronicleEntry[]>([]);
  const [ahead, setAhead] = useState<Ahead>(nothingAhead);
  const [playing, setPlaying] = useState(false);
  /** Whether the person has asked to play on after the run's ending. */
  const [playsOn, setPlaysOn] = useState(false);
  const [speed, setSpeed] = useState(1);
  const [stopAtTurns, setStopAtTurns] = useState(true);
  const [detail, setDetail] = useState<Detail>('key');
  const [follow, setFollow] = useState(true);
  const [focus, setFocus] = useState<string | null>(null);
  const [cards, setCards] = useState<Card[]>([]);
  const [daySeverity, setDaySeverity] = useState<Severity>(0);
  const [summaryOpen, setSummaryOpen] = useState(false);
  const [placeShown, setPlaceShown] = useState<string | null>(null);
  const [characterShown, setCharacterShown] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [map, setMap] = useState<MapData | null>(null);

  // What the worker's messages need to read as they come, kept current here.
  const pending = useRef(false);
  const lastTick = useRef(-1);
  const lastDate = useRef('');
  const ended = useRef(false);
  const warned = useRef(new Set<string>());
  const visited = useRef(new Set<string>());
  const lastSnapshot = useRef<RunSnapshot | null>(null);
  // The run's map as soon as the worker sends it, laid out without positions: enough to know its places and routes
  // before the positions are read.
  const places = useRef<MapData | null>(null);
  const live = useRef({ playing, stopAtTurns, focus });
  live.current = { playing, stopAtTurns, focus };

  const send = useCallback((request: Request) => {
    if (request.kind === 'step' || request.kind === 'playOn') {
      pending.current = true;
    }

    worker.current?.postMessage(request);
  }, []);

  useEffect(() => {
    /** A card for the places the followed company came to for the first time on the day that led to `after`. */
    const arrival = (before: RunSnapshot | null, after: RunSnapshot, tick: number, date: string, paused: boolean): Card | null => {
      const map = places.current;
      const company = after.companies.find((c) => c.id === live.current.focus);
      if (map === null || company === undefined || company.members.length === 0) {
        return null;
      }

      const earlier = before?.companies.find((c) => c.id === company.id);
      const reached =
        earlier === undefined
          ? company.position.kind === 'atPlace'
            ? [company.position.place]
            : []
          : placesPassed(earlier.position, company.position, map);
      const fresh = reached.filter((p) => !visited.current.has(p));
      fresh.forEach((p) => visited.current.add(p));
      const described = fresh.flatMap((id) => map.places.filter((p) => p.id === id && p.description !== null));
      return described.length === 0 ? null : { kind: 'arrival', tick, date, company: company.name, places: described, paused };
    };

    const w = new Worker(new URL('./core/worker.ts', import.meta.url), { type: 'module' });
    w.onmessage = (event: MessageEvent<Response>) => {
      const response = event.data;
      switch (response.kind) {
        case 'ready':
          setReady(true);
          break;
        case 'update': {
          const { snapshot: s, entries, started, ahead: coming } = response;
          pending.current = false;
          setError(null);
          setSnapshot(s);
          setAhead(coming);
          setChronicle((all) => (started ? entries : [...all, ...entries]));
          const newDay = started || s.tick !== lastTick.current;
          const dayDate = lastDate.current;
          const before = lastSnapshot.current;
          lastTick.current = s.tick;
          lastDate.current = s.date;
          lastSnapshot.current = s;
          if (started) {
            ended.current = s.endedBy !== null;
            warned.current = new Set(coming.rolls.filter((r) => r.inDays === 1).map((r) => r.anchor));
            visited.current = new Set();
            const focusNow = defaultFocus(s);
            live.current = { ...live.current, focus: focusNow };
            setFocus(focusNow);
            const opening = arrival(null, s, s.tick, s.date, false);
            setCards(opening === null ? [] : [opening]);
            setSummaryOpen(false);
            setPlaysOn(false);
            setPlaceShown(null);
            setCharacterShown(null);
            setDaySeverity(0);
            break;
          }

          // The run can end on a step that brings no new day: the end conditions of the last day are checked then.
          if (s.endedBy !== null && !ended.current) {
            ended.current = true;
            setPlaying(false);
            setCards([]);
            setDaySeverity(0);
            setSummaryOpen(true);
            break;
          }

          if (!newDay) {
            // A placement or withdrawal: the same day, with new chances.
            break;
          }

          const beat = beatOf(s, entries, dayDate);
          const moment = momentOf(s, coming.rolls, warned.current);
          const stop = live.current.playing && live.current.stopAtTurns && stopsFor(beat, moment, warned.current);
          moment.forEach((r) => warned.current.add(r.anchor));
          if (stop) {
            setPlaying(false);
          }

          const came = arrival(before, s, beat.tick, beat.date, stop);
          setDaySeverity(Math.max(beat.severity, came === null ? 0 : 1) as Severity);
          const shown = cardsOf(s, { arrival: came, beat, moment, paused: stop });
          setCards((was) => [...was.filter((c) => c.paused && !stop), ...shown]);
          break;
        }
        case 'map':
          places.current = mapData(response.json, null);
          void readPositions(response.path).then((positions) => setMap(mapData(response.json, positions)));
          break;
        case 'error':
          pending.current = false;
          setPlaying(false);
          setError(response.message);
          break;
      }
    };
    worker.current = w;
    return () => w.terminate();
  }, []);

  const over = snapshot?.endedBy != null;
  const next = snapshot === null ? null : nextRequest(snapshot, playsOn);
  const factor = speeds[speed].factor;
  const focused = snapshot?.companies.find((c) => c.id === focus && c.members.length > 0) ?? null;
  const foe = useMemo(
    () => (snapshot === null || map === null || focused === null ? null : nearestFoe(focused, snapshot, map)),
    [snapshot, map, focused],
  );

  // The clock: while playing, hold on the day as long as it deserves, then ask for the next.
  const foeDays = foe?.days ?? null;
  useEffect(() => {
    if (!playing || next === null || pending.current) {
      return;
    }

    const timer = setTimeout(() => send({ kind: next }), holdMs(daySeverity, factor, foeDays, ahead.severity));
    return () => clearTimeout(timer);
    // Once a day, or when the speed or play changes: not when a placement brings the same day back.
  }, [playing, snapshot?.tick, factor, next]);

  const start = (withSeed = seed) => {
    setPlaying(false);
    setSeed(withSeed);
    send({ kind: 'start', scenario, seed: withSeed });
  };

  const play = () => {
    setCards((all) => all.filter((c) => !c.paused));
    setPlaying(true);
  };

  /** Takes the offer to play on after the run's ending: the days go by again, until the person has seen enough. */
  const playOn = () => {
    setSummaryOpen(false);
    setPlaysOn(true);
    setPlaying(true);
  };

  /** Puts the first card away; when it was the last of those the clock stopped for, plays on. */
  const continueOn = () => {
    const rest = cards.slice(1);
    setCards(rest);
    if (cards[0]?.paused && !rest.some((c) => c.paused)) {
      setPlaying(true);
    }
  };

  const canStep = next !== null && !playing;
  const stopped = !playing && cards.some((c) => c.paused);

  // Space plays, pauses or continues; the right arrow steps a day; 1 to 5 pick the speed.
  const keys = useRef({ playing, stopped, canStep, next, continueOn, play });
  keys.current = { playing, stopped, canStep, next, continueOn, play };
  useEffect(() => {
    const onKey = (event: KeyboardEvent) => {
      const target = event.target as HTMLElement;
      if (target.closest('input, select, textarea') !== null || event.ctrlKey || event.metaKey || event.altKey) {
        return;
      }

      const k = keys.current;
      if (event.key === ' ') {
        event.preventDefault();
        if (k.stopped) {
          k.continueOn();
        } else if (k.playing) {
          setPlaying(false);
        } else if (k.next !== null) {
          k.play();
        }
      } else if (event.key === 'ArrowRight' && k.canStep && k.next !== null && !pending.current) {
        send({ kind: k.next });
      } else if (/^[1-5]$/.test(event.key)) {
        setSpeed(Number(event.key) - 1);
      }
    };
    window.addEventListener('keydown', onKey);
    return () => window.removeEventListener('keydown', onKey);
  }, [send]);

  const card = cards[0];
  const status = snapshot === null ? null : statusText(snapshot, { playing, stopped, playsOn });

  return (
    <div className="app">
      <header className="controls">
        <h1>LotR Tactics</h1>
        <label>
          Scenario{' '}
          <select value={scenario} onChange={(e) => setScenario(e.target.value as ScenarioId)}>
            {scenarios.map((s) => (
              <option key={s} value={s}>
                {s}
              </option>
            ))}
          </select>
        </label>
        <label>
          Seed <input value={seed} onChange={(e) => setSeed(e.target.value)} size={6} />
        </label>
        <button disabled={!ready} onClick={() => start()}>
          {ready ? 'Start' : 'Loading the core…'}
        </button>
        <span className="transport">
          {playing ? (
            <button onClick={() => setPlaying(false)} title="Pause (Space)">
              Pause
            </button>
          ) : snapshot !== null && offersToPlayOn(snapshot, playsOn) ? (
            <button onClick={playOn} className="primary" title="Watch what comes after the ending">
              Play on
            </button>
          ) : (
            <button disabled={next === null} onClick={stopped ? continueOn : play} className="primary" title="Play (Space)">
              Play
            </button>
          )}
          <button disabled={!canStep} onClick={() => next !== null && send({ kind: next })} title="One day (→)">
            Step
          </button>
        </span>
        <span className="speeds" role="group" aria-label="Speed">
          {speeds.map((s, i) => (
            <button key={s.label} aria-pressed={speed === i} className={speed === i ? 'on' : undefined} onClick={() => setSpeed(i)} title={`Speed ${s.label} (${i + 1})`}>
              {s.label}
            </button>
          ))}
        </span>
        <label title="Stop the clock when an anchor is about to roll or rolls, and at deaths, captures, battles, changes of side or hostility, successions and the verdict">
          <input type="checkbox" checked={stopAtTurns} onChange={(e) => setStopAtTurns(e.target.checked)} /> Stop at turning points
        </label>
        {status !== null && (
          <span className="status" data-testid="status">
            {status}
          </span>
        )}
      </header>

      {error !== null && (
        <p className="error" role="alert">
          Error: {error}
        </p>
      )}

      <main className="board">
        <div className="stage">
          {map === null ? (
            <div className="map map-empty">{ready ? 'Start a run to see its map.' : 'Loading the core…'}</div>
          ) : (
            <MapView
              map={map}
              snapshot={snapshot}
              glideMs={playing ? glideMs(factor) : 600}
              focus={focused?.id ?? null}
              onFocus={setFocus}
              onCharacter={setCharacterShown}
              selectedPlace={placeShown}
              onPlace={(place) => setPlaceShown((shown) => (shown === place ? null : place))}
              foe={foe}
              follow={follow}
              onFollow={setFollow}
            />
          )}
          {snapshot !== null && map !== null && <Hud snapshot={snapshot} map={map} focus={focused?.id ?? null} foe={foe} onCharacter={setCharacterShown} />}
          <div className="cards">
            {characterShown !== null && snapshot !== null && map !== null && (
              <CharacterCard character={characterShown} snapshot={snapshot} map={map} onClose={() => setCharacterShown(null)} />
            )}
            {placeShown !== null && snapshot !== null && map !== null && (
              <PlaceCard place={placeShown} map={map} snapshot={snapshot} onClose={() => setPlaceShown(null)} />
            )}
            {summaryOpen && snapshot !== null && over ? (
              <Summary
                snapshot={snapshot}
                ending={endingOf(chronicle)}
                onAgain={() => start(seed)}
                onNext={() => start(nextSeed(seed))}
                onPlayOn={playOn}
                onClose={() => setSummaryOpen(false)}
              />
            ) : (
              snapshot !== null &&
              // The card the clock stopped for alone, as the queue's head; otherwise the day's cards together.
              (card?.paused ? [card] : cards.slice(0, 4)).map((c, i) => (
                <CardView
                  key={`${lastTick.current}-${i}-${c.kind}`}
                  card={c}
                  snapshot={snapshot}
                  send={send}
                  onContinue={continueOn}
                  onClose={() => setCards((all) => all.filter((x) => x !== c))}
                />
              ))
            )}
          </div>
        </div>
        <aside className="panel">
          {snapshot !== null && (
            <>
              <section className="chronicle-section">
                <div className="section-head">
                  <h2>Chronicle</h2>
                  <span className="detail" role="group" aria-label="Chronicle detail">
                    <button aria-pressed={detail === 'key'} className={detail === 'key' ? 'on' : undefined} onClick={() => setDetail('key')}>
                      Key events
                    </button>
                    <button aria-pressed={detail === 'all'} className={detail === 'all' ? 'on' : undefined} onClick={() => setDetail('all')}>
                      Everything
                    </button>
                  </span>
                </div>
                <Chronicle entries={chronicle} detail={detail} sides={snapshot?.sides ?? []} />
              </section>
              <section className="factions-section">
                <h2>Factions</h2>
                <FactionPanel snapshot={snapshot} />
              </section>
              <section className="fate-section">
                <FatePanel snapshot={snapshot} ahead={ahead} over={over} send={send} />
              </section>
              <section className="cast-section">
                <h2>Cast</h2>
                <Cast snapshot={snapshot} shown={characterShown} onCharacter={(id) => setCharacterShown((shown) => (shown === id ? null : id))} />
              </section>
            </>
          )}
        </aside>
      </main>
    </div>
  );
}
