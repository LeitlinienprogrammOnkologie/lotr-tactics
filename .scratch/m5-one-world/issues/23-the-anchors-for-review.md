# 23: The anchors, for review

**Part:** 5C

**What to build:** `docs/war-of-the-ring/anchors.md` lists the merged anchors by arc, and the Road's new hinges, for the user's review (P11; spec, "Anchors").

**Blocked by:** 20, 21, 22

**Status:** done

- [x] Every slice anchor, with its id, arc, source, preconditions, probability, effects, whether it's a hinge, and what it follows.
- [x] Anchors that added an army the world now has from the start become orders that rewrite its goals.
- [x] Gildor's Elves in the Shire, Bombadil in the Old Forest and the decoy beds at Bree, as hinges, with what each would change.
- [x] What the slices assumed that the whole world doesn't give, and how each case is handled.
- [x] In our own words, with no text quoted from the books.
- [x] The user has reviewed it.

**Drafted (agent), 3 December 2026**, on branch `m5-23`. The document is ready for the user's review, so the last box and the status wait for it.

- **What it holds.** `docs/war-of-the-ring/anchors.md`: eleven questions with a proposal for each, the ten hinges with what each changes and at what chance, the Ring's numbers (no other list has them), 43 anchors in four arcs (19 from the slices, 24 new), the four armies the slices added as orders, what the slices assumed and how each case is handled, how Helm's Deep and the Fangorn slice differ, which anchors can roll now, what changes if the user answers the other lists differently, what was left out and why, and what later tickets must know.
- **Each arc has two tables**, both with a row per anchor that starts with its id: one with name, chance in the slice, chance proposed, hinge, what it follows and source, one with what it needs, what it does and what changed from the slice. Ten anchors alike (`the-ring-comes-to-barad-dur-` with the holder's id) share one row.
- **The new hinges.** Gildor's Elves decide whether Glorfindel clears the Last Bridge and meets Frodo, Bombadil whether Merry and Pippin leave the Old Forest alive, and the decoy beds whether the raid on the inn finds him. Each has a follower for its miss.
- **Against the cast's question 5.** With `black-riders-in-the-shire` setting the Witch-king's five hunting, Frodo arrives in 38% of 400 trial runs, and most losses come on 27 September. The proposal sends the five to Weathertop and then to the Last Bridge, and he arrives in 64%. `cast.md`'s question 5 says so now.
- **Checked with throwaway scripts**, not kept:
  - The anchors were built as data from the fixtures, and the document's tables are the same: order, names, chances in the slices and as proposed, hinges, `follows`, every id named in what an anchor needs and does, the dates, and every amount. Seven deliberate mistakes in the document were each caught.
  - Every id in backticks is in the place list, the cast, the army list or the anchors. All 19 slice anchors are there. `follows` goes round in no circle. No hinge is at 0% or 100%. No anchor adds an army.
  - How Helm's Deep and the Fangorn slice differ comes from the fixtures. The counts and links are right, there are no coordinates and no em dashes.
  - The cast's check from ticket 21 and the armies' from ticket 22 still pass.
- **Checked in the engine.** The four lists as one scenario on ticket 20's trial map load and play. On the tree merged with tickets 09 and 14 they do so too with the odds price, all the Ring's effects and the two verdicts. The hinges' figures were measured before that merge, and the 100 wars below played before and after it, with the same anchors in the same numbers but for `first-battle-of-the-fords`, which the lost hope holds back.
  - Each of the Road's hinges settled both ways, 400 runs each, from 23 September. The same for Rohan's and the Ents', from 30 February with the people where the Fangorn slice has them.
  - 100 wars to 25 March 3019. The Road's and the Ring's anchors roll, and five of Rohan's. The rest never do, because nothing yet brings Gandalf, the hunters, Merry and Pippin to Fangorn.
  - These ran on the trial map, so the figures are only a guide for ticket 29.
- **Sources.** Appendix B and the chapters, from memory and in our own words, with nothing quoted. The dates that the slices' reviews have too agree with them. The long shots say that they have no basis in the books, and the followers of a miss say "what if".
- The suite wasn't run, since nothing but documents changed.
- **For later tickets**, in full at the end of the document:
  - 25: Boromir comes to Rivendell on 7 October from Tharbad, and in Appendix B on the 24th.
  - 27: the order of the anchors matters, because `notFired` also holds for one that hasn't rolled. Every hunt that an anchor gives has a second goal, `barad-dur` at weight 0.1, which takes the Ring home. The king joins Elfhelm first and the others join the king. Seven of the slices' sentences need rewriting.
  - 28: four of the Road's hinges roll between 24 and 29 September, so whoever plays Fate has to place on them on the first days.
  - 29: `gildors-elves`, `strider-joins-at-bree` and `weathertop` move the Road most. Orders that lead into a siege need a weight near 100: at 4 the éoreds turned back at Edoras.
  - 29, or a later arc: encounters kill one of the Nine now and then, 15 times in 100 wars (question 11).

**Done (agent), 4 December 2026:** the user accepted every proposal in the document as written, so the last box is ticked and the ticket is done.

- **The document** now reads as the decided plan that ticket 27 builds from. "Questions for you" became "What the review decided": each of the eleven questions with the answer it now has, in a sentence or two, dated 4 December 2026. "If you answer the other lists differently" is gone, with its lines on what happens if Théoden starts dominated, and so are the lines on how to review it and the Ring's "for you to change". The arcs' tables are unchanged.
- **Ticket 31** makes the half that a withdrawal returns scenario data, as the spec proposed and the user accepted the same day. 27 writes it in the War of the Ring's `fate`, and waits for 31.
- The suite wasn't run, since nothing but documents changed.
