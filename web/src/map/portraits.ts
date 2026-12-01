// The portraits that depict the characters on the map, found by themselves: every src/map/portraits/<id>.jpg, named by
// the character's id in the scenario. `npm run portraits` makes them from the generated originals in web/portraits/.
// Until a character has one, the map draws a placeholder in its place: their initials on their faction's colour
// (initials.ts). The map clips each to a circle, so any square image works.
const files = import.meta.glob<string>('./portraits/*.jpg', { eager: true, query: '?url', import: 'default' });

export const portraits: Readonly<Record<string, string>> = Object.fromEntries(
  Object.entries(files).map(([path, url]) => [path.slice(path.lastIndexOf('/') + 1, -'.jpg'.length), url]),
);

