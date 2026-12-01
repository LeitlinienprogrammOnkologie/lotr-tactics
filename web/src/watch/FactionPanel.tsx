// The faction panel: each faction's disposition now on a bar from evil, on the left, to good, on the right, marked
// where a faction joins a side (±60) and where one on a side falls back to neutral (inside ±30), with the bar filled from
// the middle in the colour of the side it is on; its side; and its leader, with their state when it is not active
// (factions.ts). The needle glides as the disposition moves from day to day.
import type { RunSnapshot } from '../core/types.ts';
import { factionColours, NO_FACTION } from '../map/theme.ts';
import { barPosition, FALLS_BACK_INSIDE, JOINS_SIDE_AT, leaderText, marks, sideText, signed, zoneOf } from './factions.ts';

const share = (at: number) => `${(at * 100).toFixed(1)}%`;

export function FactionPanel({ snapshot }: { snapshot: RunSnapshot }) {
  const colours = factionColours(snapshot.factions);
  const middle = barPosition(0);
  return (
    <>
      <p className="muted factions-key">
        A faction joins a side at ±{JOINS_SIDE_AT}, and falls back to neutral inside ±{FALLS_BACK_INSIDE}.
      </p>
      <ul className="factions" data-testid="factions">
        {snapshot.factions.map((faction) => {
          const at = barPosition(faction.disposition);
          return (
            <li key={faction.id} className={`faction side-${faction.side} zone-${zoneOf(faction.disposition)}`} data-faction={faction.id}>
              <div className="faction-head">
                <span className="swatch" style={{ background: colours.get(faction.id) ?? NO_FACTION }} aria-hidden="true" />
                <span className="faction-name">{faction.name}</span>
                <span className="faction-side">{sideText(faction.side)}</span>
                <span className="disposition" title="Disposition, from −100 (evil) to +100 (good)">
                  {signed(faction.disposition)}
                </span>
              </div>
              <div
                className="disposition-bar"
                role="meter"
                aria-label={`${faction.name}'s disposition`}
                aria-valuemin={-100}
                aria-valuemax={100}
                aria-valuenow={faction.disposition}
                aria-valuetext={`${signed(faction.disposition)}, ${sideText(faction.side)}`}
              >
                <span className="fill" style={{ left: share(Math.min(at, middle)), width: share(Math.abs(at - middle)) }} />
                {marks.map((mark) => (
                  <span
                    key={mark.disposition}
                    className={`mark${mark.joins ? ' joins' : ''}`}
                    style={{ left: share(mark.at) }}
                    title={mark.joins ? `Joins the ${mark.disposition > 0 ? 'good' : 'evil'} side at ${signed(mark.disposition)}` : `Falls back to neutral inside ${signed(mark.disposition)}`}
                  />
                ))}
                <span className="needle" style={{ left: share(at) }} />
              </div>
              <div className="faction-leader muted">{leaderText(faction, snapshot)}</div>
            </li>
          );
        })}
      </ul>
    </>
  );
}
