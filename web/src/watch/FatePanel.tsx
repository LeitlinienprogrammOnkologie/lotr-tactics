// Fate's panel: the fate points left, as pips, and each anchor as a card with its chance as a bar, whether it is still
// to come, about to roll (from the worker's lookahead), came to pass or did not, the placements on it, and buttons to
// shift it by ten or twenty points either way or withdraw.
import type { Ahead, Request } from '../core/protocol.ts';
import type { AnchorSnapshot, PlacementSnapshot, RunSnapshot } from '../core/types.ts';

export const percent = (p: number) => `${Math.round(p * 1000) / 10}%`;

const placementState: Record<PlacementSnapshot['state'], string> = {
  pending: 'pending',
  standing: 'standing',
  spent: 'spent',
  refunded: 'refunded',
  locked: 'locked',
  tooLate: 'too late',
  overBudget: 'over budget',
};

export const describePlacement = (p: PlacementSnapshot) =>
  `${p.shift > 0 ? '+' : ''}${p.shift} on day ${p.tick} · ${placementState[p.state]}`;

export function FatePips({ snapshot }: { snapshot: RunSnapshot }) {
  const { fate } = snapshot;
  const committed = fate.budget - fate.free;
  return (
    <p className="fate-points" data-testid="fate" title={`Spent ${fate.spent}, refunded ${fate.refunded}, locked ${fate.locked}`}>
      <span className="pips" aria-hidden="true">
        {Array.from({ length: fate.budget }, (_, i) => (
          <span key={i} className={i < committed ? 'pip used' : 'pip'} />
        ))}
      </span>
      <span>
        {fate.free} of {fate.budget} fate points free
      </span>
    </p>
  );
}

export function ShiftButtons({ anchor, disabled, send }: { anchor: AnchorSnapshot; disabled: boolean; send: (r: Request) => void }) {
  return (
    <span className="shifts">
      {[-20, -10, 10, 20].map((shift) => (
        <button
          key={shift}
          type="button"
          disabled={disabled}
          className={shift > 0 ? 'raise' : 'lower'}
          aria-label={`${shift > 0 ? '+' : '−'}${Math.abs(shift)}`}
          title={`${shift > 0 ? 'Raise' : 'Lower'} the chance of ${anchor.name} by ${Math.abs(shift)} points`}
          onClick={() => send({ kind: 'place', anchor: anchor.id, shift })}
        >
          {shift > 0 ? '+' : '−'}
          {Math.abs(shift)}
        </button>
      ))}
    </span>
  );
}

export function FatePanel({
  snapshot,
  ahead,
  over,
  send,
}: {
  snapshot: RunSnapshot;
  ahead: Ahead;
  over: boolean;
  send: (r: Request) => void;
}) {
  const soon = new Map(ahead.rolls.map((r) => [r.anchor, r.inDays]));
  return (
    <>
      <h2>Fate</h2>
      <FatePips snapshot={snapshot} />
      <ul className="anchors">
        {snapshot.anchors.map((anchor) => {
          const rolled = anchor.rolledOn !== null;
          const inDays = soon.get(anchor.id);
          const status = rolled
            ? anchor.fired
              ? `Came to pass on day ${anchor.rolledOn}`
              : `Did not come to pass (day ${anchor.rolledOn})`
            : inDays === undefined
              ? 'Still to come'
              : inDays === 1
                ? 'It rolls in the day ahead'
                : `It rolls in ${inDays} days`;
          const state = rolled ? (anchor.fired ? 'fired' : 'missed') : inDays !== undefined ? 'soon' : 'pending';
          const standing = anchor.placements.some((p) => p.state === 'standing' || p.state === 'pending');
          return (
            <li key={anchor.id} className={`anchor ${state}`} data-anchor={anchor.id}>
              <div className="anchor-head">
                <span className="anchor-name">{anchor.name}</span>
                <span className="chance">{percent(anchor.probability)}</span>
              </div>
              <div className="chance-bar" aria-hidden="true">
                <span style={{ width: percent(Math.min(Math.max(anchor.probability, 0), 1)) }} />
              </div>
              <div className="anchor-status">{status}</div>
              {anchor.placements.length > 0 && (
                <div className="placements" data-testid="placements">
                  {anchor.placements.map(describePlacement).join(', ')}
                </div>
              )}
              {!rolled && (
                <div className="anchor-actions">
                  <ShiftButtons anchor={anchor} disabled={over} send={send} />
                  <button type="button" disabled={over || !standing} onClick={() => send({ kind: 'withdraw', anchor: anchor.id })}>
                    Withdraw
                  </button>
                </div>
              )}
            </li>
          );
        })}
      </ul>
    </>
  );
}
