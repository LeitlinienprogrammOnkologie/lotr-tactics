// The cards that lay a run's turning points over the map, as strategy games pop up their events: an anchor about to
// roll (Fate's moment, with the buttons to shift it there and then), a day that brought something worth seeing (the
// rolls of the anchors that day, with their chances and outcomes, and its entries), the followed company coming to a
// place for the first time (what the place is, as journey games make their landmarks set pieces), the war's verdict, a
// place the person picked on the map, and the end of the run, with the offer to play on.
import type { Request } from '../core/protocol.ts';
import type { AnchorSnapshot, RunSnapshot } from '../core/types.ts';
import type { MapData, MapPlace } from '../map/mapData.ts';
import { FatePips, ShiftButtons } from './FatePanel.tsx';
import { PointButtons } from './WarAnchors.tsx';
import { verdictText } from './ending.ts';
import { percent } from './fate.ts';
import { strongest, toneOf, withoutDate, type Beat } from './pacing.ts';

/** How many entries a card lists; the rest are in the chronicle. */
const CARD_ROOM = 4;

/**
 * What a card shows: the anchors about to roll, a day's beat, the war's verdict on the day it came, or the places the
 * followed company came to for the first time that day. `paused` when the clock stopped for it.
 */
export type Card =
  | { kind: 'moment'; anchors: { anchor: string; inDays: number }[]; paused: boolean }
  | { kind: 'beat'; beat: Beat; paused: boolean }
  | { kind: 'verdict'; tick: number; date: string; side: string; text: string; paused: boolean }
  | { kind: 'arrival'; tick: number; date: string; company: string; places: Pick<MapPlace, 'id' | 'name' | 'description'>[]; paused: boolean };

export function CardView({
  card,
  snapshot,
  send,
  onContinue,
  onClose,
}: {
  card: Card;
  snapshot: RunSnapshot;
  send: (r: Request) => void;
  onContinue: () => void;
  onClose: () => void;
}) {
  const footer = (
    <div className="card-actions">
      {card.paused ? (
        <button type="button" className="primary" onClick={onContinue} autoFocus>
          Continue <kbd>Space</kbd>
        </button>
      ) : (
        <button type="button" onClick={onClose}>
          Dismiss
        </button>
      )}
    </div>
  );

  if (card.kind === 'arrival') {
    return (
      <div className="card tone-place" role="status" aria-label={`${card.company} come to ${card.places.map((p) => p.name).join(' and ')}`} data-testid="card">
        <div className="card-kicker">
          Day {card.tick} · {card.date} · {card.company}
        </div>
        {card.places.map((place) => (
          <div key={place.id} className="place-entry">
            <div className="place-title">{place.name}</div>
            {place.description !== null && <p>{place.description}</p>}
          </div>
        ))}
        {card.paused && footer}
      </div>
    );
  }

  if (card.kind === 'verdict') {
    return (
      <div className="card tone-end" role="status" aria-label="The war is decided" data-testid="verdict-card">
        <div className="card-kicker">
          The war is decided · day {card.tick} · {card.date}
        </div>
        <div className="place-title">For {card.side}</div>
        <p>{card.text}</p>
        {snapshot.endedBy === null && <p className="muted">The run plays on until it ends, and Fate can still act.</p>}
        {footer}
      </div>
    );
  }

  if (card.kind === 'moment') {
    const anchors = card.anchors
      .map((a) => ({ ...a, snapshot: snapshot.anchors.find((s) => s.id === a.anchor) }))
      .filter((a): a is { anchor: string; inDays: number; snapshot: AnchorSnapshot } => a.snapshot !== undefined);
    return (
      <div className="card tone-fate" role="dialog" aria-label="Fate's moment" data-testid="card">
        <div className="card-kicker">
          Fate's moment · day {snapshot.tick} · {snapshot.date}
        </div>
        <p>
          {anchors.length === 1 ? 'This may come to pass' : 'These may come to pass'} in the day ahead. Fate can shift
          {anchors.length === 1 ? ' its chance' : ' their chances'} now, before {anchors.length === 1 ? 'it rolls' : 'they roll'}.
        </p>
        {anchors.map(({ anchor, snapshot: a }) => (
          <div key={anchor} className="roll">
            <div className="roll-head">
              <span className="roll-name">{a.name}</span>
              <span className="chance">{percent(a.probability)}</span>
            </div>
            <div className="chance-bar" aria-hidden="true">
              <span style={{ width: percent(Math.min(Math.max(a.probability, 0), 1)) }} />
            </div>
            {snapshot.fate.odds === undefined ? (
              <ShiftButtons anchor={a} disabled={false} send={send} />
            ) : (
              <PointButtons anchor={a} fate={snapshot.fate} disabled={false} send={send} />
            )}
          </div>
        ))}
        <FatePips snapshot={snapshot} />
        {footer}
      </div>
    );
  }

  const { beat } = card;
  const { shown, more } = strongest(beat.entries, beat.rolls.length > 0 ? CARD_ROOM - 1 : CARD_ROOM);
  const tone = beat.rolls.length > 0 ? 'fate' : beat.entries.length > 0 ? toneOf(beat.entries[beat.entries.length - 1].kind, snapshot.sides) : 'routine';
  return (
    <div className={`card tone-${tone}${beat.severity < 2 ? ' minor' : ''}`} role="status" aria-label={`Day ${beat.tick}`} data-testid="card">
      <div className="card-kicker">
        Day {beat.tick} · {beat.date}
      </div>
      {beat.rolls.map((a) => (
        <div key={a.id} className={`roll ${a.fired ? 'fired' : 'missed'}`}>
          <div className="roll-head">
            <span className="roll-name">{a.name}</span>
            <span className="chance">{percent(a.probability)}</span>
          </div>
          <div className="chance-bar" aria-hidden="true">
            <span style={{ width: percent(Math.min(Math.max(a.probability, 0), 1)) }} />
          </div>
          <div className="outcome">{a.fired ? 'It came to pass.' : 'It did not come to pass.'}</div>
        </div>
      ))}
      {shown.length > 0 && (
        <ul className="card-entries">
          {shown.map((e, i) => (
            <li key={i} className={`tone-${toneOf(e.kind, snapshot.sides)}`}>
              {withoutDate(e)}
            </li>
          ))}
        </ul>
      )}
      {more > 0 && <p className="muted">And {more} more in the chronicle.</p>}
      {(beat.severity === 2 || card.paused) && footer}
    </div>
  );
}

/** A place the person picked on the map: what it is, who holds it, how strongly, and who is there now. */
export function PlaceCard({ place, map, snapshot, onClose }: { place: string; map: MapData; snapshot: RunSnapshot; onClose: () => void }) {
  const info = map.places.find((p) => p.id === place);
  if (info === undefined) {
    return null;
  }

  const state = snapshot.places.find((p) => p.id === place);
  const owner = state?.owner == null ? null : (snapshot.factions.find((f) => f.id === state.owner)?.name ?? state.owner);
  const here = [
    ...snapshot.companies.filter((c) => c.members.length > 0 && c.position.kind === 'atPlace' && c.position.place === place).map((c) => c.name),
    ...snapshot.armies.filter((a) => a.position.kind === 'atPlace' && a.position.place === place).map((a) => a.name),
  ];
  const ways = map.routes
    .filter((r) => r.between.includes(place))
    .map((r) => {
      const other = r.between[0] === place ? r.between[1] : r.between[0];
      return `${map.places.find((p) => p.id === other)?.name ?? other} (${r.travelDays} ${r.travelDays === 1 ? 'day' : 'days'}, ${r.terrain})`;
    });
  return (
    <div className="card tone-place place-card" role="dialog" aria-label={info.name} data-testid="place-card">
      <div className="card-kicker">
        <span>Place</span>
        <button type="button" className="close" aria-label="Close" onClick={onClose}>
          ×
        </button>
      </div>
      <div className="place-title">{info.name}</div>
      {info.description !== null && <p>{info.description}</p>}
      <p className="muted">
        {owner === null ? 'Held by no one' : `Held by ${owner}`}
        {(state?.fortifications ?? 0) > 0 ? `, fortifications ${state!.fortifications}` : ''}.{' '}
        {here.length > 0 ? `Here now: ${here.join(', ')}.` : 'No one is here now.'}
      </p>
      {ways.length > 0 && <p className="muted">Ways on: {ways.join('; ')}.</p>}
    </div>
  );
}

/** How the run ended and was decided, set against what Fate did: the anchors that came to pass, and the fate points spent. */
export function Summary({
  snapshot,
  ending,
  onAgain,
  onNext,
  onPlayOn,
  onClose,
}: {
  snapshot: RunSnapshot;
  ending: string | null;
  onAgain: () => void;
  onNext: () => void;
  onPlayOn: () => void;
  onClose: () => void;
}) {
  const fired = snapshot.anchors.filter((a) => a.fired);
  const { fate } = snapshot;
  const verdict = verdictText(snapshot);
  return (
    <div className="card summary tone-end" role="dialog" aria-label="The run is over" data-testid="summary">
      <div className="card-kicker">
        The run is over · day {snapshot.tick} · {snapshot.date}
      </div>
      {ending !== null && <p className="ending">{ending}</p>}
      {verdict !== null && <p data-testid="summary-verdict">{verdict}</p>}
      <p>
        {fired.length} of {snapshot.anchors.length} anchors came to pass. Fate spent {fate.spent} of {fate.budget} points
        {fate.locked > 0 ? `, and ${fate.locked} stay locked on anchors that never came` : ''}
        {fate.lost === undefined ? '' : `, and lost ${fate.lost} to withdrawals`}.
      </p>
      <ul className="summary-anchors">
        {snapshot.anchors.map((a) => (
          <li key={a.id} className={a.rolledOn === null ? 'never' : a.fired ? 'fired' : 'missed'}>
            <span className="mark" aria-hidden="true">
              {a.rolledOn === null ? '–' : a.fired ? '✓' : '✗'}
            </span>{' '}
            {a.name}{' '}
            <span className="muted">
              {a.rolledOn === null ? 'never rolled' : `${percent(a.probability)}, day ${a.rolledOn}`}
            </span>
          </li>
        ))}
      </ul>
      <div className="card-actions">
        <button type="button" className="primary" onClick={onNext}>
          Play the next seed
        </button>
        <button type="button" onClick={onAgain}>
          Replay this seed
        </button>
        <button type="button" onClick={onPlayOn} title="Watch what comes after: nothing ends the run again, and Fate can no longer act">
          Play on
        </button>
        <button type="button" onClick={onClose}>
          Close
        </button>
      </div>
    </div>
  );
}

/** The ending entry's text, without its date, or null if the run has none. */
export const endingOf = (entries: readonly { kind: string; date: string; text: string; tick: number; knownTo: string[] }[]) => {
  const ending = [...entries].reverse().find((e) => e.kind === 'ending');
  return ending === undefined ? null : withoutDate(ending);
};
