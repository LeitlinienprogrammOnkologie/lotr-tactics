# 10: The viewer shows many sides

**What to build:** The viewer reads sides and hostility from the snapshot instead of assuming good and evil (spec, "Viewer"). The slices look exactly as they do now, and the invented test world plays with three sides.

**Blocked by:** 08, 09

**Status:** ready-for-agent

- [ ] `core/types.ts` takes sides, hostility and per-side dispositions from the snapshot. `Side` is no longer `'neutral' | 'good' | 'evil'`.
- [ ] Colours: sides take colours from a palette in declaration order, the first side getting today's good colour and the second today's evil colour. Tokens, trails and the legend use them. The fixed colours per faction id stay.
- [ ] The faction panel shows each faction's side, leader and leaning across the sides. For exactly two hostile sides that's today's single bar marked at ±30 and ±60. With more, it's a small bar per side marked at +30 and +60. The thresholds still mirror the core's.
- [ ] The map shows a battle at a place where two hostile sides are present. Danger and the nearest foe use hostility, not the hard-coded `opposite()` in `map/travel.ts`.
- [ ] A change of hostility is a turning point with a card, as a change of side is. The pacing's tones no longer depend on `joinsGood`.
- [ ] With no choice of whom to follow yet, the clock follows the biggest company of the first declared side.
- [ ] The scenario list includes the invented test world.
- [ ] `node --test` covers the palette, the per-side bars and the battle marker. The existing viewer tests pass, and the smoke check plays all four fixtures.
