// The faction panel: each faction's leaning across the sides now, its side, and its leader, with their state when it is
// not active (factions.ts). With exactly two sides hostile to each other, the leaning is one bar from the second side, on
// the left, to the first, on the right, marked where a faction joins a side (±60) and where one on a side falls back to
// neutral (inside ±30). Otherwise it is a small bar for each side, in the order they are declared, marked at +60 and +30.
// A bar is filled from the middle, in the colour of the side the faction is on, and grey on the others' bars. The needles
// glide as the dispositions move from day to day. A run of more factions than the panel shows whole, such as the War of
// the Ring's, has each on a line, grouped by side.
import type { CSSProperties } from 'react';
import { NEUTRAL, sideText } from '../core/sides.ts';
import type { FactionSnapshot, RunSnapshot } from '../core/types.ts';
import { factionColours, NO_FACTION, sideColours } from '../map/theme.ts';
import {
  barPosition,
  crowded,
  DISPOSITION_LIMIT,
  factionGroups,
  FALLS_BACK_INSIDE,
  JOINS_SIDE_AT,
  leaderNote,
  leaderText,
  leaningOf,
  marks,
  sideMarks,
  signed,
  theSide,
  zoneOf,
  type Leaning,
} from './factions.ts';

const share = (at: number) => `${(at * 100).toFixed(1)}%`;

/** A style that gives the CSS a side's colour, or none for neutral, which the CSS draws grey. */
const inColour = (colour: string | undefined) => (colour === undefined ? undefined : ({ '--side': colour } as CSSProperties));

export function FactionPanel({ snapshot }: { snapshot: RunSnapshot }) {
  const colours = factionColours(snapshot.factions, snapshot.sides);
  const sides = sideColours(snapshot.sides);
  const leanings = snapshot.factions.map((faction) => leaningOf(faction, snapshot));
  const key = leanings.every((leaning) => leaning.kind === 'between') ? (
    <p className="muted factions-key">
      A faction joins a side at ±{JOINS_SIDE_AT}, and falls back to neutral inside ±{FALLS_BACK_INSIDE}.
    </p>
  ) : (
    <p className="muted factions-key">
      A faction joins a side at +{JOINS_SIDE_AT} toward it, and falls back to neutral inside +{FALLS_BACK_INSIDE}.
    </p>
  );
  if (crowded(snapshot)) {
    return (
      <>
        {key}
        <FactionLines snapshot={snapshot} colours={colours} sides={sides} />
      </>
    );
  }

  return (
    <>
      {key}
      <ul className="factions" data-testid="factions">
        {snapshot.factions.map((faction, i) => {
          const leaning = leanings[i];
          const zone = leaning.kind === 'between' ? ` zone-${zoneOf(leaning.disposition)}` : '';
          return (
            <li key={faction.id} className={`faction${zone}`} data-faction={faction.id} style={inColour(sides.get(faction.side))}>
              <div className="faction-head">
                <span className="swatch" style={{ background: colours.get(faction.id) ?? NO_FACTION }} aria-hidden="true" />
                <span className="faction-name">{faction.name}</span>
                <span className="faction-side">{sideText(snapshot, faction.side)}</span>
                {leaning.kind === 'between' && (
                  <span className="disposition" title={`Disposition, from −${DISPOSITION_LIMIT} (${leaning.second.name}) to +${DISPOSITION_LIMIT} (${leaning.first.name})`}>
                    {signed(leaning.disposition)}
                  </span>
                )}
              </div>
              {leaning.kind === 'between' ? (
                <Bar
                  className="between"
                  label={`${faction.name}'s disposition`}
                  valueText={`${signed(leaning.disposition)}, ${sideText(snapshot, faction.side)}`}
                  disposition={leaning.disposition}
                  marks={marks.map((mark) => ({ ...mark, side: mark.disposition > 0 ? leaning.first : leaning.second }))}
                />
              ) : (
                <SideBars faction={faction} bars={leaning.bars} sides={sides} />
              )}
              <div className="faction-leader muted">{leaderText(faction, snapshot)}</div>
            </li>
          );
        })}
      </ul>
    </>
  );
}

/**
 * A run of more factions than the panel shows whole: each faction on a line, its leader told below it only when they
 * are not active, grouped under its side, which folds, in a list of its own height that scrolls.
 */
function FactionLines({ snapshot, colours, sides }: { snapshot: RunSnapshot; colours: ReadonlyMap<string, string>; sides: ReadonlyMap<string, string> }) {
  return (
    <div className="factions crowded" data-testid="factions">
      {factionGroups(snapshot).map(({ side, factions }) => (
        <details key={side?.id ?? NEUTRAL} className="faction-group" data-side={side?.id ?? NEUTRAL} open style={inColour(side && sides.get(side.id))}>
          <summary>
            {side === undefined ? 'Neutral' : side.name} <span className="muted">{factions.length}</span>
          </summary>
          <ul>
            {factions.map((faction) => {
              const leaning = leaningOf(faction, snapshot);
              const note = leaderNote(faction, snapshot);
              const zone = leaning.kind === 'between' ? ` zone-${zoneOf(leaning.disposition)}` : '';
              return (
                <li key={faction.id} className={`faction line${zone}`} data-faction={faction.id} title={leaderText(faction, snapshot)} style={inColour(sides.get(faction.side))}>
                  <span className="swatch" style={{ background: colours.get(faction.id) ?? NO_FACTION }} aria-hidden="true" />
                  <span className="faction-name">{faction.name}</span>
                  {leaning.kind === 'between' ? (
                    <>
                      <Bar
                        className="between"
                        label={`${faction.name}'s disposition`}
                        valueText={`${signed(leaning.disposition)}, ${sideText(snapshot, faction.side)}`}
                        disposition={leaning.disposition}
                        marks={marks.map((mark) => ({ ...mark, side: mark.disposition > 0 ? leaning.first : leaning.second }))}
                      />
                      <span className="disposition" title={`Disposition, from −${DISPOSITION_LIMIT} (${leaning.second.name}) to +${DISPOSITION_LIMIT} (${leaning.first.name})`}>
                        {signed(leaning.disposition)}
                      </span>
                    </>
                  ) : (
                    <SideBars faction={faction} bars={leaning.bars} sides={sides} />
                  )}
                  {note !== null && <span className="faction-leader muted">{note}</span>}
                </li>
              );
            })}
          </ul>
        </details>
      ))}
    </div>
  );
}

type PerSide = Extract<Leaning, { kind: 'perSide' }>;

/** A small bar for each side, with the side's name before it and the faction's disposition toward it after. */
function SideBars({ faction, bars, sides }: { faction: FactionSnapshot; bars: PerSide['bars']; sides: ReadonlyMap<string, string> }) {
  return (
    <div className="side-bars">
      {bars.map(({ side, disposition, on }) => (
        <div key={side.id} className={`side-bar${on ? ' on' : ''}`} data-side={side.id} style={inColour(sides.get(side.id))}>
          <span className="side-name" title={side.name}>
            {side.name}
          </span>
          <Bar
            className="toward"
            label={`${faction.name}'s disposition toward ${side.name}`}
            valueText={`${signed(disposition)}${on ? `, on ${theSide(side)}` : ''}`}
            disposition={disposition}
            marks={sideMarks.map((mark) => ({ ...mark, side }))}
          />
          <span className="disposition" title={`Disposition toward ${side.name}, from −${DISPOSITION_LIMIT} to +${DISPOSITION_LIMIT}`}>
            {signed(disposition)}
          </span>
        </div>
      ))}
    </div>
  );
}

/** A disposition on a bar from -100 to +100, filled from the middle, with its marks and a needle where it stands. */
function Bar({
  className,
  label,
  valueText,
  disposition,
  marks: shown,
}: {
  className: 'between' | 'toward';
  label: string;
  valueText: string;
  disposition: number;
  marks: ((typeof marks)[number] & { side: PerSide['bars'][number]['side'] })[];
}) {
  const at = barPosition(disposition);
  const middle = barPosition(0);
  return (
    <div
      className={`disposition-bar ${className}`}
      role="meter"
      aria-label={label}
      aria-valuemin={-DISPOSITION_LIMIT}
      aria-valuemax={DISPOSITION_LIMIT}
      aria-valuenow={disposition}
      aria-valuetext={valueText}
    >
      <span className="fill" style={{ left: share(Math.min(at, middle)), width: share(Math.abs(at - middle)) }} />
      {shown.map((mark) => (
        <span
          key={mark.disposition}
          className={`mark${mark.joins ? ' joins' : ''}`}
          style={{ left: share(mark.at) }}
          title={mark.joins ? `Joins ${theSide(mark.side)} at ${signed(mark.disposition)}` : `Falls back to neutral inside ${signed(mark.disposition)}`}
        />
      ))}
      <span className="needle" style={{ left: share(at) }} />
    </div>
  );
}
