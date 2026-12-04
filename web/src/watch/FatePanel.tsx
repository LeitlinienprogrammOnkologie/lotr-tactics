// Fate's panel: the fate points left, as pips, and the anchors. Where the odds price her points they are listed by arc
// (WarAnchors.tsx). Where a point buys percentage points, as in the slices, they are listed in the scenario's order, each as a card
// with its chance as a bar, whether it is still to come, about to roll (from the worker's lookahead), came to pass or did not, the
// placements on it, and buttons to shift it by ten or twenty points either way or withdraw.
import type { Ahead, Request } from '../core/protocol.ts';
import type { AnchorSnapshot, RunSnapshot } from '../core/types.ts';
import type { Soon } from './anchors.ts';
import { canWithdraw, describePlacement, percent, rollText } from './fate.ts';
import { WarAnchors } from './WarAnchors.tsx';

export function FatePips({ snapshot }: { snapshot: RunSnapshot }) {
  const { fate } = snapshot;
  const committed = fate.budget - fate.free;
  const lost = fate.lost ?? 0;
  return (
    <p
      className="fate-points"
      data-testid="fate"
      title={`Spent ${fate.spent}, refunded ${fate.refunded}, locked ${fate.locked}${lost > 0 ? `, lost ${lost}` : ''}`}
    >
      <span className="pips" aria-hidden="true">
        {Array.from({ length: fate.budget }, (_, i) => (
          <span key={i} className={i < lost ? 'pip used lost' : i < committed ? 'pip used' : 'pip'} />
        ))}
      </span>
      <span>
        {fate.free} of {fate.budget} fate points free
        {lost > 0 && `, ${lost} lost`}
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
  const { odds } = snapshot.fate;
  return (
    <>
      <h2>Fate</h2>
      <FatePips snapshot={snapshot} />
      {odds === undefined ? (
        <EveryAnchor snapshot={snapshot} soon={soon} over={over} send={send} />
      ) : (
        <WarAnchors snapshot={snapshot} odds={odds} soon={soon} over={over} send={send} />
      )}
    </>
  );
}

function EveryAnchor({ snapshot, soon, over, send }: { snapshot: RunSnapshot; soon: Soon; over: boolean; send: (r: Request) => void }) {
  return (
    <ul className="anchors">
      {snapshot.anchors.map((anchor) => {
        const rolled = anchor.rolledOn !== null;
        const inDays = soon.get(anchor.id);
        const state = rolled ? (anchor.fired ? 'fired' : 'missed') : inDays !== undefined ? 'soon' : 'pending';
        return (
          <li key={anchor.id} className={`anchor ${state}`} data-anchor={anchor.id}>
            <div className="anchor-head">
              <span className="anchor-name">{anchor.name}</span>
              <span className="chance">{percent(anchor.probability)}</span>
            </div>
            <div className="chance-bar" aria-hidden="true">
              <span style={{ width: percent(Math.min(Math.max(anchor.probability, 0), 1)) }} />
            </div>
            <div className="anchor-status">{rollText(anchor, inDays)}</div>
            {anchor.placements.length > 0 && (
              <div className="placements" data-testid="placements">
                {anchor.placements.map(describePlacement).join(', ')}
              </div>
            )}
            {!rolled && (
              <div className="anchor-actions">
                <ShiftButtons anchor={anchor} disabled={over} send={send} />
                <button type="button" disabled={over || !canWithdraw(anchor)} onClick={() => send({ kind: 'withdraw', anchor: anchor.id })}>
                  Withdraw
                </button>
              </div>
            )}
          </li>
        );
      })}
    </ul>
  );
}
