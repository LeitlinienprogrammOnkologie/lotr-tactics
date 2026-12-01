# 11: Anchor preconditions on battles, owners and armies

**What to build:** Anchors can depend on the war (spec, "Anchors"). New preconditions: a battle is being fought at a place; a place is owned by a faction or a side; an army is at a place. They combine with the existing ones (who is where, date windows, anchors fired) in the same way.

**Blocked by:** 02, 05

**Status:** ready-for-agent

- [ ] An anchor with a "battle at a place" precondition rolls on the first day a battle is fought there, and never if no battle is.
- [ ] An anchor with a "place owned by" precondition rolls once the owner matches, whether it was the owner from the start or after a capture.
- [ ] An anchor with an "army at a place" precondition rolls once that army is there, and never if the army has routed or been destroyed first.
- [ ] Fate placements on such anchors work as on any other.
- [ ] Bad precondition data fails to load, naming the field.
