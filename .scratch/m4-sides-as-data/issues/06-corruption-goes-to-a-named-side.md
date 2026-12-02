# 06: Corruption goes to a named side

**What to build:** A corrupted character switches to the side named by what corrupted them, not to "the opposite side" (spec, "Corruption to a named side"; design §5). Today the switched-to side is worked out as `Opposite()` of the character's own side in `CharacterStates`, so a neutral character whose will runs out is corrupted to neutral.

**Blocked by:** 02

**Status:** ready-for-agent

- [ ] An item that can corrupt (with a drain or a claim) names the side it corrupts to, in `items[].corruptsTo`. The road to Rivendell fixture's Ring names `evil`.
- [ ] A character whose will runs out, or who claims an item, is corrupted to that item's side. With several such items held, the first in scenario order wins.
- [ ] An anchor's change of state to corrupted names the side, in a `side` field.
- [ ] It's a load error, naming the field, if an item that can corrupt names no side or an unknown one, or if an anchor corrupts with no side.
- [ ] The side is recorded when they're corrupted. They're in play for it, and they search for, report to and decide by the first faction on that side, as now. Their faction changing side later doesn't change theirs.
- [ ] A neutral character is corrupted to the named side. A character already on the named side is corrupted but stays on it, as a Ring-bearer of Sauron's side would.
- [ ] Tests cover corruption by drain, by claim and by anchor, a neutral character, and three sides.
- [ ] The golden runs, target shares and speed checks pass unchanged.

## Comments

- 2026-12-02: The user decided the case the spec left open, a will that runs out with no corrupting item held (an anchor's `adjustPool` drained it, as the Weathertop wound lowers Frodo's will): **the effect names the side**. An anchor effect that lowers a will names `corruptsTo`, and the loader rejects one that doesn't. When a will runs out, the first corrupting item the character holds, in scenario order, decides the side; with none held, the side of the last effect that lowered their will does. The road to Rivendell fixture's two will-lowering anchors name `evil`, and its golden runs must not move.
