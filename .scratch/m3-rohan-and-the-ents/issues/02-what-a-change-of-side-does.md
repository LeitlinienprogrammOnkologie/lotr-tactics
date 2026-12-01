# 02: What a change of side does

**What to build:** Everything that depends on side reads the faction's current side each day, so a change of side made at the end of a day takes effect everywhere the next day (spec, "What a change of side does"). Today some of it is fixed at the start or at load: the ending rule's record of which sides have stood, a corrupted character's side worked out as the opposite of their faction's, and load-time checks on army leaders and capture goals.

**Blocked by:** 01

**Status:** ready-for-agent

- [ ] **Armies**: an army becomes hostile, or stops being hostile, to the other side's armies, through battles, detection and captures. A battle ends when one side has no army left at the place, through a change of side as through anything else, with the usual battle-ends entry.
- [ ] **Capture goals**: a capture goal on a place the army's own side now owns counts as holding it.
- [ ] **Companies**: members on opposite sides (good and evil) part ways, the newly opposed one leaving alone, as a corrupted character does. Neutrals may travel with either side.
- [ ] **Captives**: a captive whose captors are no longer of the side opposed to them walks free, with the escape-style entry.
- [ ] **Corrupted characters**: they're on the side they switched to, recorded when they were corrupted. A test shows the faction changing side afterwards doesn't change theirs, and that redemption returns them to their faction's current side.
- [ ] **Ending rule**: it counts the new sides at once. A side that gains its first character during a run can fall from then on. A swayed faction can reopen a fallen side's last stand (design §10, ADR-0003).
- [ ] **Leaders**: an army leader whose faction changes side relative to the army is handled the way the existing leader rules handle a switch of side.
- [ ] Beliefs are kept as they are.
- [ ] Each of these is tested through the run on a synthetic scenario, using the shift-a-disposition effect to change sides.
- [ ] Milestones 1 and 2's golden runs, target shares and speed checks pass unchanged.
- [ ] **Docs**: ADR-0002's amendment says sides are open to see, like owners. Design §5 records the corrupted character's recorded side, and §10 the side gaining its first character.

## Comments
