// How the viewer colours factions. The core knows nothing of Middle-earth (ADR-0005), but the viewer's look is its
// own: the slice scenarios' factions get colours chosen for them, and any other faction a colour by its side.
import type { FactionSnapshot, Side } from '../core/types.ts';

const chosen: Record<string, string> = {
  'free-peoples': '#2f6db5',
  rohan: '#3f8f3a',
  fangorn: '#7a6a2c',
  mordor: '#b3261e',
  isengard: '#5b5f66',
};

const bySide: Record<Side, string[]> = {
  good: ['#2f6db5', '#3f8f3a', '#b7841f', '#2a8a8a'],
  evil: ['#b3261e', '#5b5f66', '#6d3fa0'],
  neutral: ['#8a8070'],
};

/** A colour for each faction: its own if it has one, otherwise the next one free for its side. */
export function factionColours(factions: readonly FactionSnapshot[]): Map<string, string> {
  const used = new Set<string>();
  const colours = new Map<string, string>();
  for (const faction of factions) {
    const colour = chosen[faction.id];
    if (colour !== undefined) {
      colours.set(faction.id, colour);
      used.add(colour);
    }
  }

  for (const faction of factions) {
    if (!colours.has(faction.id)) {
      const palette = bySide[faction.side];
      const colour = palette.find((c) => !used.has(c)) ?? palette[colours.size % palette.length];
      colours.set(faction.id, colour);
      used.add(colour);
    }
  }

  return colours;
}

/** The colour for anything that belongs to no faction. */
export const NO_FACTION = '#8a8070';
