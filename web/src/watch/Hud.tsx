// The status over the map, always in view, as journey games keep theirs: the company or army the viewer follows, where
// it is making for and how far off that is, how near its foe is (a meter that fills as the foe closes), and for a company
// each of its members, with their portraits, and their will and hope, or for an army its strength, its morale and its
// leader.
import type { RunSnapshot } from '../core/types.ts';
import type { MapData } from '../map/mapData.ts';
import { initials } from '../map/initials.ts';
import { portraits } from '../map/portraits.ts';
import { daysText, type Followed, type Foe } from '../map/travel.ts';
import { stateText } from './states.ts';

/** How near a foe has to be for the meter to show anything: this many days or less. */
const METER_DAYS = 6;

export function Hud({
  snapshot,
  map,
  followed,
  foe,
  onCharacter,
}: {
  snapshot: RunSnapshot;
  map: MapData;
  followed: Followed | null;
  foe: Foe | null;
  onCharacter: (character: string) => void;
}) {
  if (followed === null) {
    return null;
  }

  const placeName = (id: string) => map.places.find((p) => p.id === id)?.name ?? id;
  const { position } = followed;
  const left = position.kind === 'onRoute' ? position.routeDays - position.daysTravelled : 0;
  const near = daysText(left, '');
  const where =
    position.kind === 'atPlace'
      ? `At ${placeName(position.place)}`
      : `Making for ${placeName(position.to)}, ${near === '' ? 'nearly there' : `${near} away`}`;
  const closeness = foe === null ? 0 : Math.max(0, Math.min(1, 1 - foe.days / METER_DAYS));
  const danger = foe === null || foe.days > 3 ? 'calm' : foe.days > 1 ? 'near' : 'close';
  const army = followed.kind === 'army' ? snapshot.armies.find((a) => a.id === followed.id) : undefined;
  const members =
    followed.kind === 'company'
      ? (snapshot.companies.find((c) => c.id === followed.id)?.members ?? [])
      : army?.leader == null
        ? []
        : [army.leader];
  return (
    <div className="hud" data-testid="hud" data-kind={followed.kind}>
      <div className="hud-company">{followed.name}</div>
      <div className="hud-where">{where}</div>
      {army !== undefined && (
        <div className="hud-army" data-testid="hud-army">
          <span>
            {snapshot.factions.find((f) => f.id === army.faction)?.name ?? army.faction} · strength {army.strength.toLocaleString('en')} · morale{' '}
            {Math.round(army.morale)}
          </span>
          <span className="pool morale" aria-label={`morale ${Math.round(army.morale)}`}>
            <span style={{ width: `${Math.max(0, Math.min(army.morale, 100))}%` }} />
          </span>
          {army.leader === null && <span className="muted">No leader</span>}
        </div>
      )}
      <div className={`hud-foe ${danger}`} title="Travel days to the nearest company or army of a side hostile to theirs">
        <span className="hud-label">{foe === null ? 'No foe can reach them' : `${foe.name}: ${daysText(foe.days)}`}</span>
        <span className="meter" aria-hidden="true">
          <span style={{ width: `${Math.round(closeness * 100)}%` }} />
        </span>
      </div>
      <ul className="hud-members">
        {members.map((id) => {
          const c = snapshot.characters.find((x) => x.id === id);
          if (c === undefined) {
            return null;
          }

          return (
            <li
              key={id}
              className={`state-${c.state}`}
              title={`${c.name}${army === undefined ? '' : ', who leads them'}: ${stateText(c, snapshot)}, will ${Math.round(c.will)}, hope ${Math.round(c.hope)}. Click for their card`}
              onClick={() => onCharacter(id)}
            >
              {portraits[id] === undefined ? (
                <span className="hud-portrait placeholder" aria-hidden="true">
                  {initials(c.name)}
                </span>
              ) : (
                <img className="hud-portrait" src={portraits[id]} alt="" />
              )}
              <span className="hud-name">{c.name}</span>
              <span className="pool will" aria-label={`will ${Math.round(c.will)}`}>
                <span style={{ width: `${Math.max(0, Math.min(c.will, 100))}%` }} />
              </span>
              <span className="pool hope" aria-label={`hope ${Math.round(c.hope)}`}>
                <span style={{ width: `${Math.max(0, Math.min(c.hope, 100))}%` }} />
              </span>
            </li>
          );
        })}
      </ul>
    </div>
  );
}
