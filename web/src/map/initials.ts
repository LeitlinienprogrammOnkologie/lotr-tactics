// The initials a character's placeholder shows on the map until they have a portrait.

const ordinals = ['first', 'second', 'third', 'fourth', 'fifth', 'sixth', 'seventh', 'eighth', 'ninth', 'tenth', 'eleventh', 'twelfth'];

const romans = ['I', 'II', 'III', 'IV', 'V', 'VI', 'VII', 'VIII', 'IX', 'X', 'XI', 'XII'];

/**
 * The initials a placeholder shows for a name, at most three characters: "Frodo" gives "F", "The Witch-king" gives "WK",
 * a name with an ordinal in it the initial of its last word and the number, so "The first Black Rider" gives "R1", and a
 * name numbered in roman numerals the initial of its first word and the number, so "Bard II" gives "B2".
 */
export function initials(name: string): string {
  const words = name.split(/[\s-]+/).filter((w) => w.length > 0 && !/^(the|of)$/i.test(w));
  if (words.length === 0) {
    return '?';
  }

  const capital = (word: string) => word[0].toLocaleUpperCase();
  const last = words[words.length - 1];
  const ordinal = words.findIndex((w) => ordinals.includes(w.toLowerCase()));
  if (ordinal >= 0 && words.length > 1) {
    return `${capital(last)}${ordinals.indexOf(words[ordinal].toLowerCase()) + 1}`;
  }

  const roman = words.findIndex((w, i) => i > 0 && romans.includes(w));
  if (roman >= 0) {
    return `${capital(words[0])}${romans.indexOf(words[roman]) + 1}`;
  }

  return words.length === 1 ? capital(words[0]) : `${capital(words[0])}${capital(last)}`;
}
