// The records the core writes as JSON, as RunJson writes them (src/LotrTactics.Core/Snapshots).

export interface RunSnapshot {
  tick: number;
  date: string;
  endedBy: string | null;
  companies: CompanySnapshot[];
  armies: ArmySnapshot[];
  places: PlaceSnapshot[];
  /** The scenario's sides, in the order it declares them. */
  sides: SideSnapshot[];
  /** The pairs of sides hostile to each other now, each as its two sides' ids. */
  hostility: [string, string][];
  factions: FactionSnapshot[];
  characters: CharacterSnapshot[];
  anchors: AnchorSnapshot[];
  fate: FateSnapshot;
  incidents: IncidentsSnapshot;
  /** What decided the war, for which side and when. Left out until something has, and always in a scenario without verdicts. */
  verdict?: VerdictSnapshot;
  /** How many days the run has been played on past its ending. Left out while it is none. */
  daysPlayedOn?: number;
}

export interface VerdictSnapshot {
  /** The id of the verdict condition that decided it, or of the ending, such as `crown-wins`. */
  id: string;
  /** The id of the side it was decided for, never `neutral`. */
  side: Side;
  tick: number;
}

export interface CompanySnapshot {
  id: string;
  name: string;
  members: string[];
  position: PositionSnapshot;
}

export interface ArmySnapshot {
  id: string;
  name: string;
  faction: string;
  strength: number;
  morale: number;
  leader: string | null;
  position: PositionSnapshot;
}

export type PositionSnapshot =
  | { kind: 'atPlace'; place: string }
  | { kind: 'onRoute'; route: string; from: string; to: string; daysTravelled: number; routeDays: number };

export interface PlaceSnapshot {
  id: string;
  owner: string | null;
  /** How strongly the place is built for defence: 0 for an open place. */
  fortifications: number;
}

export interface FactionSnapshot {
  id: string;
  name: string;
  /** The id of the side it is on now, or `neutral` when it is on none. */
  side: Side;
  /** Its disposition toward the first declared side now, from -100 to +100 (design §5). The viewer reads `dispositions`. */
  disposition: number;
  /** Its disposition now toward each of the scenario's sides, in declaration order, each from -100 to +100. */
  dispositions: DispositionSnapshot[];
  /** The character id of its leader now, or null if it has none. */
  leader: string | null;
}

export interface SideSnapshot {
  id: string;
  name: string;
}

export interface DispositionSnapshot {
  /** The side's id. */
  side: string;
  disposition: number;
}

/** A side's id, as the scenario declares it in `sides`, or `neutral` for no side (src/core/sides.ts). */
export type Side = string;

export interface CharacterSnapshot {
  id: string;
  name: string;
  /** The faction they are in now, or null if they are in none. */
  faction: string | null;
  state: 'active' | 'corrupted' | 'subdued' | 'gaveUp' | 'killed';
  /** The character id of the one who dominates them now, or null if no one does. A dominated character is subdued. */
  dominatedBy: string | null;
  will: number;
  hope: number;
  /** Their mostly fixed measures of ability, each from 1 to 10 (design §5). */
  ratings: RatingsSnapshot;
  /** The names of the items they hold now. */
  items: string[];
}

export interface RatingsSnapshot {
  prowess: number;
  stealth: number;
  perception: number;
  leadership: number;
  persuasion: number;
}

export interface AnchorSnapshot {
  id: string;
  name: string;
  rolledOn: number | null;
  fired: boolean;
  /** The chance it would roll at now, with the placements standing on it, or the one it rolled at. */
  probability: number;
  placements: PlacementSnapshot[];
  /** Whether the story swings on it. Left out if not. Where points are priced by the odds, Fate can place only on these. */
  hinge?: boolean;
  /** Where the event comes from, in the scenario's own words. Left out if the scenario doesn't say. */
  source?: string;
  /** The name of the arc it belongs to. Left out in a scenario of a single file. */
  arc?: string;
  /** The id of the anchor it follows from, which need not be a hinge and may follow another itself. Left out if none. */
  follows?: string;
  /**
   * The chance a hinge yet to roll would roll at once the early bonus counts for every point standing on it now, which is
   * `probability` if it does already or none stands there. Only where points are priced by the odds.
   */
  earlyProbability?: number;
  /** What withdrawing from it now would return and lose, with either price. Left out while no placement stands on it. */
  withdrawal?: { returns: number; loses: number };
  /**
   * The first tick the scenario's dates let it roll on, its own or those of an anchor it needs to have fired. Left out once
   * they do, and once it has rolled.
   */
  opens?: number;
  /** Whether it has not rolled and never will, by its dates or by what the anchors it depends on did. Left out if not. */
  passed?: boolean;
}

export interface PlacementSnapshot {
  shift: number;
  tick: number;
  cost: number;
  state: 'pending' | 'standing' | 'spent' | 'refunded' | 'locked' | 'tooLate' | 'overBudget';
  settledOn: number | null;
  /** How much of its cost withdrawing it lost, if any. Only where points are priced by the odds. */
  lost?: number;
}

export interface FateSnapshot {
  budget: number;
  free: number;
  spent: number;
  refunded: number;
  locked: number;
  /** The points withdrawals lost, if any. Only where points are priced by the odds. */
  lost?: number;
  /** The price, where points are priced by the odds. Without it, a placement shifts any anchor by percentage points. */
  odds?: OddsSnapshot;
}

/** Points priced by the odds: a placement is a whole number of points on a hinge, for (+) or against (−), never both. */
export interface OddsSnapshot {
  /** What a point for a hinge multiplies its odds by, and one against divides them by. */
  perPoint: number;
  /** The most points that can stand on one hinge, for or against. */
  limit: number;
  /** The days a placement must have stood when its hinge rolls to count as early. */
  earlyDays: number;
  /** How many times each point of an early placement counts. */
  earlyFactor: number;
  /** The share, from 0 to 1, of the points placed before its day that a withdrawal returns, rounded down over all of them. */
  withdrawalReturns: number;
}

/** What decides which incidents can still happen (design §4.1). */
export interface IncidentsSnapshot {
  /** The place incidents that have happened, which never happen again in the run, in the scenario's order. */
  spent: string[];
  /** Every common incident that has happened, with the tick it last happened on, from which its cooldown runs. */
  cooldowns: { incident: string; lastMet: number }[];
  /** Every common incident each company or army has met, which it never meets again, in the order they happened. */
  commonsMet: { incident: string; subject: string }[];
  /** The part of the next day's travel or march each company or army lost to incidents today, by id. */
  delays: { subject: string; days: number }[];
}

export interface ChronicleEntry {
  tick: number;
  date: string;
  text: string;
  knownTo: string[];
  /** What kind of event it is: its template's key, such as "departure" or "sightingAtPlace", or "anchor" or "ending". */
  kind: string;
}

export interface ChroniclePage {
  entries: ChronicleEntry[];
  /** How many entries the true chronicle holds now: pass it to the next call. */
  seen: number;
}

export interface StepResult {
  tick: number;
  endedBy: string | null;
}

export interface PlacementMade {
  anchor: string;
  shift: number;
  tick: number;
}

export interface WithdrawalMade {
  anchor: string;
  tick: number;
}
