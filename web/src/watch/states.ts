// A character's state in words, as the map, the status panel, the cast and the cards say it (design §5): a dominated
// character is subdued, but is said to be dominated by their dominator, by name, rather than held captive.
import { sideText } from '../core/sides.ts';
import type { CharacterSnapshot, RunSnapshot } from '../core/types.ts';

/** A state in words. */
export const describe = (state: CharacterSnapshot['state']) =>
  ({ active: 'active', corrupted: 'corrupted', subdued: 'subdued, held captive', gaveUp: 'gave up', killed: 'killed' })[state];

/** The name of the character who dominates `character`, or null if no one does. */
export function dominatorOf(character: CharacterSnapshot, snapshot: RunSnapshot): string | null {
  if (character.dominatedBy === null) {
    return null;
  }

  return snapshot.characters.find((c) => c.id === character.dominatedBy)?.name ?? character.dominatedBy;
}

/** The state `character` is in now, in words: "dominated by" their dominator for a dominated character. */
export function stateText(character: CharacterSnapshot, snapshot: RunSnapshot): string {
  const dominator = dominatorOf(character, snapshot);
  return dominator === null ? describe(character.state) : `dominated by ${dominator}`;
}

/**
 * Who `character` stands with, as their card says it: their faction and the side they are on now, "The realm, the West
 * side", or for one in no faction their own side, "In no faction, the West side", or "In no faction, neutral".
 */
export function allegianceText(character: CharacterSnapshot, snapshot: RunSnapshot): string {
  const faction = character.faction === null ? undefined : snapshot.factions.find((f) => f.id === character.faction);
  return `${faction?.name ?? 'In no faction'}, ${sideText(snapshot, character.side)}`;
}
