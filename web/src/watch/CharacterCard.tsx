// A named character's card: their portrait, faction and state (who dominates them, for a dominated character), where
// they are and with whom, the army they lead, the items they hold, their will and hope (the pools that drain and
// recover), and their five ratings (design §5). Opened from the cast list, the followed company's members over the map,
// or a character's circle on the map.
import type { CharacterSnapshot, RatingsSnapshot, RunSnapshot } from '../core/types.ts';
import type { MapData } from '../map/mapData.ts';
import { initials } from '../map/initials.ts';
import { portraits } from '../map/portraits.ts';
import { sideText } from '../core/sides.ts';
import { factionColours, NO_FACTION } from '../map/theme.ts';
import { daysText } from '../map/travel.ts';
import { dominatorOf, stateText } from './states.ts';

/** The highest a rating goes (design §5: ratings run from 1 to 10). */
const RATING_MAX = 10;

/** The ratings in the order design §5 lists them, with what each is used for. */
const ratings: { key: keyof RatingsSnapshot; label: string; use: string }[] = [
  { key: 'prowess', label: 'Prowess', use: 'Fighting and duels' },
  { key: 'stealth', label: 'Stealth', use: 'Avoiding detection' },
  { key: 'perception', label: 'Perception', use: 'Detecting others' },
  { key: 'leadership', label: 'Leadership', use: 'Army morale, battle bonuses, holding a company together' },
  { key: 'persuasion', label: 'Persuasion', use: 'Swaying neutrals as an envoy' },
];

/** A character's portrait, or until they have one, their initials on their faction's colour. */
export function Portrait({ character, colour, className }: { character: CharacterSnapshot; colour: string; className: string }) {
  const portrait = portraits[character.id];
  return portrait === undefined ? (
    <span className={`${className} placeholder`} style={{ background: colour }} aria-hidden="true">
      {initials(character.name)}
    </span>
  ) : (
    <img className={className} src={portrait} alt="" />
  );
}

/** Where the character is now, and with whom, as a sentence. */
function whereabouts(character: CharacterSnapshot, snapshot: RunSnapshot, map: MapData): string {
  if (character.state === 'killed') {
    return 'Fallen.';
  }

  const company = snapshot.companies.find((c) => c.members.includes(character.id));
  if (company === undefined) {
    return 'Nowhere on the map.';
  }

  const placeName = (id: string) => map.places.find((p) => p.id === id)?.name ?? id;
  const { position } = company;
  const left = position.kind === 'onRoute' ? daysText(position.routeDays - position.daysTravelled, '') : '';
  const where =
    position.kind === 'atPlace'
      ? `at ${placeName(position.place)}`
      : `on the way from ${placeName(position.from)} to ${placeName(position.to)}, ${left === '' ? 'nearly there' : `${left} to go`}`;
  const alone = company.members.length === 1;
  // A dominated character is subdued too, but stays where they are, in no captor's company.
  const held = character.state === 'subdued' && character.dominatedBy === null;
  const withWhom = held ? `Held captive by ${company.name}` : alone ? 'Alone' : `With ${company.name}`;
  return `${withWhom}, ${where}.`;
}

function Bar({ value, className, label }: { value: number; className: string; label: string }) {
  return (
    <div className="stat">
      <span className="stat-label">{label}</span>
      <span className={`pool ${className}`} aria-hidden="true">
        <span style={{ width: `${Math.max(0, Math.min(value, 100))}%` }} />
      </span>
      <span className="stat-value">{Math.round(value)}</span>
    </div>
  );
}

export function CharacterCard({
  character: id,
  snapshot,
  map,
  onClose,
}: {
  character: string;
  snapshot: RunSnapshot;
  map: MapData;
  onClose: () => void;
}) {
  const character = snapshot.characters.find((c) => c.id === id);
  if (character === undefined) {
    return null;
  }

  const faction = character.faction === null ? null : (snapshot.factions.find((f) => f.id === character.faction) ?? null);
  const colour = faction === null ? NO_FACTION : (factionColours(snapshot.factions, snapshot.sides).get(faction.id) ?? NO_FACTION);
  const leads = snapshot.armies.filter((a) => a.leader === character.id);
  const allegiance = faction === null ? 'In no faction' : `${faction.name}, ${sideText(snapshot, faction.side)}`;
  return (
    <div className={`card character-card state-${character.state}`} style={{ borderLeftColor: colour }} role="dialog" aria-label={character.name} data-testid="character-card">
      <div className="card-kicker">
        <span>Character</span>
        <button type="button" className="close" aria-label="Close" onClick={onClose}>
          ×
        </button>
      </div>
      <div className="character-head">
        <Portrait character={character} colour={colour} className="character-portrait" />
        <div>
          <div className="place-title">{character.name}</div>
          <div className="muted">{allegiance}</div>
          <div className={`character-state state-${character.state}`} data-testid="character-state">
            {stateText(character, snapshot)}
          </div>
        </div>
      </div>
      <p className="muted">
        {whereabouts(character, snapshot, map)}
        {leads.length > 0 && ` Leads ${leads.map((a) => `${a.name} (strength ${a.strength}, morale ${Math.round(a.morale)})`).join(' and ')}.`}
        {character.items.length > 0 && ` Holds ${character.items.join(' and ')}.`}
      </p>
      <div className="stats" aria-label="Pools">
        <Bar value={character.will} className="will" label="Will" />
        <Bar value={character.hope} className="hope" label="Hope" />
      </div>
      <div className="stats ratings" aria-label="Ratings">
        {ratings.map(({ key, label, use }) => {
          const value = character.ratings[key];
          return (
            <div key={key} className="stat" title={`${label}: ${use}`}>
              <span className="stat-label">{label}</span>
              <span className="rating-pips" aria-hidden="true">
                {Array.from({ length: RATING_MAX }, (_, i) => (
                  <span key={i} className={i < value ? 'on' : undefined} />
                ))}
              </span>
              <span className="stat-value" aria-label={`${label} ${value} of ${RATING_MAX}`}>
                {value}
              </span>
            </div>
          );
        })}
      </div>
    </div>
  );
}

/** Every named character, by faction, each a button that opens their card, saying who dominates a dominated one. */
export function Cast({ snapshot, shown, onCharacter }: { snapshot: RunSnapshot; shown: string | null; onCharacter: (id: string) => void }) {
  const colours = factionColours(snapshot.factions, snapshot.sides);
  const groups = [
    ...snapshot.factions.map((f) => ({ id: f.id, name: f.name, colour: colours.get(f.id) ?? NO_FACTION })),
    { id: null, name: 'In no faction', colour: NO_FACTION },
  ]
    .map((g) => ({ ...g, members: snapshot.characters.filter((c) => c.faction === g.id) }))
    .filter((g) => g.members.length > 0);
  return (
    <div className="cast">
      {groups.map((g) => (
        <div key={g.id ?? 'none'} className="cast-group">
          <div className="cast-faction">{g.name}</div>
          <ul>
            {g.members.map((c) => {
              const dominator = dominatorOf(c, snapshot);
              return (
                <li key={c.id}>
                  <button
                    type="button"
                    className={`cast-member state-${c.state}${shown === c.id ? ' on' : ''}`}
                    aria-pressed={shown === c.id}
                    onClick={() => onCharacter(c.id)}
                    title={`${c.name}: ${stateText(c, snapshot)}`}
                  >
                    <Portrait character={c} colour={g.colour} className="cast-portrait" />
                    <span className="cast-name">{c.name}</span>
                    {dominator !== null && <span className="cast-note">dominated by {dominator}</span>}
                  </button>
                </li>
              );
            })}
          </ul>
        </div>
      ))}
    </div>
  );
}
