// Fate's anchors where the odds price her points, as in a whole war (design §3, §11): every anchor from the first day, by arc and
// near ones first, with those that follow from another folded under it (anchors.ts). A hinge yet to come has its source, its
// chance now and once the early bonus counts for the points on it, a button for a point against and one for, and one to withdraw
// that says what would come back. The others have no buttons. How far a hinge would move the war is for her to judge.
import type { Request } from '../core/protocol.ts';
import type { AnchorSnapshot, FateSnapshot, OddsSnapshot, RunSnapshot } from '../core/types.ts';
import { groupsOf, isToCome, type Family, type Soon } from './anchors.ts';
import { canWithdraw, chancesText, describePlacement, followersText, percent, priceText, toComeText, whenText, whyNotPlace, withdrawText } from './fate.ts';

type Send = (r: Request) => void;

/** The buttons for a point against a hinge and one for it. One the core would refuse is off, and says why. */
export function PointButtons({ anchor, fate, disabled, send }: { anchor: AnchorSnapshot; fate: FateSnapshot; disabled: boolean; send: Send }) {
  return (
    <span className="shifts">
      {([-1, 1] as const).map((point) => {
        const why = whyNotPlace(anchor, fate, point);
        return (
          <button
            key={point}
            type="button"
            disabled={disabled || why !== null}
            className={point > 0 ? 'raise' : 'lower'}
            title={why ?? `One point ${point > 0 ? 'for' : 'against'} ${anchor.name}`}
            onClick={() => send({ kind: 'place', anchor: anchor.id, shift: point })}
          >
            {point > 0 ? '+1 more likely' : '−1 less likely'}
          </button>
        );
      })}
    </span>
  );
}

interface Shown {
  snapshot: RunSnapshot;
  odds: OddsSnapshot;
  soon: Soon;
  over: boolean;
  send: Send;
}

export function WarAnchors(shown: Shown) {
  const groups = groupsOf(shown.snapshot.anchors, shown.soon);
  const list = (families: Family[]) => (
    <ul className="anchors">
      {families.map((family) => (
        <FamilyItem key={family.anchor.id} family={family} {...shown} />
      ))}
    </ul>
  );
  return (
    <div className="war">
      <p className="muted">{priceText(shown.odds)}</p>
      {groups.length === 1 && groups[0].arc === null
        ? list(groups[0].families)
        : groups.map((group) => (
            // Open to begin with, and then as the person leaves it.
            <details key={group.arc ?? ''} className="arc" data-arc={group.arc ?? ''} open>
              <summary>
                <span className="arc-name">{group.arc ?? 'In no arc'}</span> <span className="muted">{toComeText(group)}</span>
              </summary>
              {list(group.families)}
            </details>
          ))}
    </div>
  );
}

/** How an anchor stands, which colours it. */
const stateOf = (anchor: AnchorSnapshot, soon: Soon) =>
  anchor.rolledOn !== null ? (anchor.fired ? 'fired' : 'missed') : soon.has(anchor.id) ? 'soon' : anchor.passed ? 'missed' : 'pending';

function FamilyItem({ family: { anchor, followers }, snapshot, odds, soon, over, send }: Shown & { family: Family }) {
  const follows = snapshot.anchors.find((a) => a.id === anchor.follows);
  const chances = chancesText(anchor, odds);
  return (
    <li className={`anchor ${stateOf(anchor, soon)}${anchor.hinge ? ' hinge' : ''}`} data-anchor={anchor.id}>
      <AnchorHead anchor={anchor} />
      {anchor.hinge && isToCome(anchor) && (
        <div className="chance-bar" aria-hidden="true">
          <span style={{ width: percent(anchor.probability) }} />
        </div>
      )}
      {chances !== null && (
        <div className="chances" data-testid="chances">
          {chances}
        </div>
      )}
      <AnchorStatus anchor={anchor} soon={soon} />
      {follows !== undefined && <div className="anchor-status">Follows {follows.name}</div>}
      {anchor.placements.length > 0 && (
        <div className="placements" data-testid="placements">
          {anchor.placements.map(describePlacement).join(', ')}
        </div>
      )}
      {anchor.hinge && anchor.rolledOn === null && (
        <div className="anchor-actions">
          <PointButtons anchor={anchor} fate={snapshot.fate} disabled={over} send={send} />
          <button type="button" disabled={over || !canWithdraw(anchor)} onClick={() => send({ kind: 'withdraw', anchor: anchor.id })}>
            {withdrawText(anchor)}
          </button>
        </div>
      )}
      {followers.length > 0 && (
        <details className="followers">
          <summary>{followersText(followers, soon)}</summary>
          <ul>
            {followers.map((f) => (
              <li key={f.anchor.id} className={stateOf(f.anchor, soon)} data-anchor={f.anchor.id} style={{ marginLeft: `${(f.depth - 1) * 0.8}rem` }}>
                <AnchorHead anchor={f.anchor} />
                <AnchorStatus anchor={f.anchor} soon={soon} />
              </li>
            ))}
          </ul>
        </details>
      )}
    </li>
  );
}

function AnchorHead({ anchor }: { anchor: AnchorSnapshot }) {
  return (
    <div className="anchor-head">
      <span className="anchor-name">{anchor.name}</span>
      <span className="chance">{percent(anchor.probability)}</span>
    </div>
  );
}

/** When it rolls or what came of it, and where the event comes from. */
function AnchorStatus({ anchor, soon }: { anchor: AnchorSnapshot; soon: Soon }) {
  return (
    <div className="anchor-status">
      <span className="when">{whenText(anchor, soon.get(anchor.id))}</span>
      {anchor.source !== undefined && <> · {anchor.source}</>}
    </div>
  );
}
