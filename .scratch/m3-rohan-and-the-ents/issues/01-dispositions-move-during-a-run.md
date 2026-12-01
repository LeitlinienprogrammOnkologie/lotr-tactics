# 01: Dispositions move during a run

**What to build:** A faction's disposition can change during a run, and its side follows with the gap between ±60 and ±30 (spec, "Dispositions and sides"). The run keeps each faction's disposition and side, starting from the scenario's. A faction can be marked fixed. The first thing that moves a disposition is a new anchor effect, **shift a disposition**. A new anchor precondition, **a faction is on a side**, lets anchors depend on it. A change of side is a chronicle entry known to every faction. A scenario with nothing that moves a disposition plays exactly as before.

What a change of side does to armies, companies, captives and the ending rule is ticket 02. This ticket only makes the side change and be seen.

**Blocked by:** None (can start immediately)

**Status:** ready-for-agent

- [ ] The run exposes each faction's current disposition and side. A faction starts on the side its disposition gives at ±60, and neutral otherwise.
- [ ] A faction joins a side when its disposition reaches +60 or −60, and falls back to neutral only when it comes inside ±30. Dispositions stay between −100 and +100.
- [ ] A faction marked `fixed` never moves. A shift on it is skipped and noted, like any effect that can't apply.
- [ ] The shift-a-disposition effect (a faction and a signed amount) moves the faction, and the side follows the thresholds.
- [ ] The faction-on-a-side precondition (good, evil or neutral) holds or fails on the side at the end of the day.
- [ ] A change of side gets an entry from a new scenario template (joins good, joins evil, falls back to neutral), known to every faction. The template is needed only when the scenario can move a disposition.
- [ ] Bad data fails to load with an error naming the field: an unknown faction in a shift or precondition, a non-integer amount, or an unknown side.
- [ ] Milestones 1 and 2's golden runs, target shares and speed checks pass unchanged.
- [ ] The glossary defines **fixed** with an _Avoid_ list and sharpens disposition, side and neutral. Design §5 says the gap is now real.

## Comments
