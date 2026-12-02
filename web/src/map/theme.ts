// How the viewer colours sides and factions. The core knows nothing of Middle-earth (ADR-0005), but the viewer's look is
// its own: the slice scenarios' factions get colours chosen for them, each side a colour by the order it is declared
// in, and any other faction a colour from its side's palette.
import type { FactionSnapshot, SideSnapshot } from '../core/types.ts';

const chosen: Record<string, string> = {
  'free-peoples': '#2f6db5',
  rohan: '#3f8f3a',
  fangorn: '#7a6a2c',
  mordor: '#b3261e',
  isengard: '#5b5f66',
};

/**
 * A palette for each side in the order sides are declared, the side's own colour first: the first side takes the blue
 * the good side always had, the second the red of the evil side. Past the last, the palettes come round again.
 */
const bySide: string[][] = [
  ['#2f6db5', '#3f8f3a', '#b7841f', '#2a8a8a'],
  ['#b3261e', '#5b5f66', '#8c3b5c'],
  ['#6d3fa0', '#9467bd'],
  ['#c06a1b', '#8a5a2b'],
];

/** The colour for anything that belongs to no faction, and for a faction on no side. */
export const NO_FACTION = '#8a8070';

const paletteOf = (sides: readonly SideSnapshot[], side: string): string[] => {
  const at = sides.findIndex((s) => s.id === side);
  return at < 0 ? [NO_FACTION] : bySide[at % bySide.length];
};

/** Each side's colour, by its id, in the order the sides are declared. */
export function sideColours(sides: readonly SideSnapshot[]): Map<string, string> {
  return new Map(sides.map((s) => [s.id, paletteOf(sides, s.id)[0]]));
}

/** A colour for each faction: its own if it has one, otherwise the next one free in the palette of the side it is on. */
export function factionColours(factions: readonly FactionSnapshot[], sides: readonly SideSnapshot[]): Map<string, string> {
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
      const palette = paletteOf(sides, faction.side);
      const colour = palette.find((c) => !used.has(c)) ?? palette[colours.size % palette.length];
      colours.set(faction.id, colour);
      used.add(colour);
    }
  }

  return colours;
}
