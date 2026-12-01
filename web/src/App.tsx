// A bare page that proves the core in the browser (ticket 05): start a run of a slice scenario, step or play it, read
// its chronicle and its anchors, and let Fate place or withdraw while it plays. Not the viewer: no map, no styling.
import { useEffect, useRef, useState } from 'react';
import { scenarios, type Request, type Response, type ScenarioId } from './engine/protocol.ts';
import type { ChronicleEntry, RunSnapshot } from './engine/types.ts';

export function App() {
  const worker = useRef<Worker | null>(null);
  const [ready, setReady] = useState(false);
  const [scenario, setScenario] = useState<ScenarioId>('road-to-rivendell');
  const [seed, setSeed] = useState('1');
  const [snapshot, setSnapshot] = useState<RunSnapshot | null>(null);
  const [chronicle, setChronicle] = useState<ChronicleEntry[]>([]);
  const [playing, setPlaying] = useState(false);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    const w = new Worker(new URL('./engine/worker.ts', import.meta.url), { type: 'module' });
    w.onmessage = (event: MessageEvent<Response>) => {
      const response = event.data;
      switch (response.kind) {
        case 'ready':
          setReady(true);
          break;
        case 'update':
          setError(null);
          setSnapshot(response.snapshot);
          setPlaying(response.playing);
          setChronicle((entries) => (response.started ? response.entries : [...entries, ...response.entries]));
          break;
        case 'error':
          setError(response.message);
          break;
      }
    };
    worker.current = w;
    return () => w.terminate();
  }, []);

  const send = (request: Request) => worker.current?.postMessage(request);
  const over = snapshot?.endedBy != null;

  return (
    <main>
      <h1>LotR Tactics: the core in the browser</h1>
      <p>
        <label>
          Scenario{' '}
          <select value={scenario} onChange={(e) => setScenario(e.target.value as ScenarioId)}>
            {scenarios.map((s) => (
              <option key={s} value={s}>
                {s}
              </option>
            ))}
          </select>
        </label>{' '}
        <label>
          Seed <input value={seed} onChange={(e) => setSeed(e.target.value)} size={8} />
        </label>{' '}
        <button disabled={!ready} onClick={() => send({ kind: 'start', scenario, seed })}>
          {ready ? 'Start' : 'Loading the engine…'}
        </button>{' '}
        <button disabled={snapshot === null || over || playing} onClick={() => send({ kind: 'step' })}>
          Step
        </button>{' '}
        <button disabled={snapshot === null || over || playing} onClick={() => send({ kind: 'play' })}>
          Play
        </button>{' '}
        <button disabled={!playing} onClick={() => send({ kind: 'pause' })}>
          Pause
        </button>
      </p>

      {error !== null && <p role="alert">Error: {error}</p>}

      {snapshot !== null && (
        <>
          <p data-testid="status">
            Tick {snapshot.tick}, {snapshot.date}
            {over ? `. Ended by ${snapshot.endedBy}.` : playing ? ', playing…' : ''}
          </p>
          <Anchors snapshot={snapshot} disabled={over} send={send} />
          <h2>Chronicle</h2>
          <ol data-testid="chronicle">
            {chronicle.map((entry, i) => (
              <li key={i}>{entry.text}</li>
            ))}
          </ol>
        </>
      )}
    </main>
  );
}

function Anchors({ snapshot, disabled, send }: { snapshot: RunSnapshot; disabled: boolean; send: (r: Request) => void }) {
  const [shifts, setShifts] = useState<Record<string, string>>({});
  const { fate } = snapshot;

  return (
    <>
      <h2>Anchors</h2>
      <p data-testid="fate">
        Fate points: budget {fate.budget}, free {fate.free}, spent {fate.spent}, refunded {fate.refunded}, locked{' '}
        {fate.locked}.
      </p>
      <table>
        <thead>
          <tr>
            <th>Anchor</th>
            <th>Chance</th>
            <th>Rolled</th>
            <th>Placements</th>
            <th>Fate</th>
          </tr>
        </thead>
        <tbody>
          {snapshot.anchors.map((anchor) => {
            const shift = shifts[anchor.id] ?? '10';
            return (
              <tr key={anchor.id} data-anchor={anchor.id}>
                <td>{anchor.name}</td>
                <td>{Math.round(anchor.probability * 1000) / 10}%</td>
                <td>{anchor.rolledOn === null ? '' : `tick ${anchor.rolledOn}, ${anchor.fired ? 'fired' : 'missed'}`}</td>
                <td>
                  {anchor.placements
                    .map((p) => `${p.shift > 0 ? '+' : ''}${p.shift}@${p.tick} ${p.state}`)
                    .join(', ')}
                </td>
                <td>
                  <input
                    aria-label={`Shift for ${anchor.name}`}
                    value={shift}
                    onChange={(e) => setShifts({ ...shifts, [anchor.id]: e.target.value })}
                    size={4}
                  />{' '}
                  <button disabled={disabled} onClick={() => send({ kind: 'place', anchor: anchor.id, shift: Number(shift) })}>
                    Place
                  </button>{' '}
                  <button disabled={disabled} onClick={() => send({ kind: 'withdraw', anchor: anchor.id })}>
                    Withdraw
                  </button>
                </td>
              </tr>
            );
          })}
        </tbody>
      </table>
    </>
  );
}
