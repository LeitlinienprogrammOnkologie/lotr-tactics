# 21: The cast, for review

**Part:** 5C

**What to build:** `docs/war-of-the-ring/cast.md` lists the factions and characters on 23 September 3018 for the user's review (P11; spec, "The starting world, 23 September 3018").

**Blocked by:** None, can start immediately

**Status:** done

- [x] Every faction, with its side, dispositions, leader, line of succession, resistance and what it cares about.
- [x] Every character who acts in Appendix B in 3018–3019, leads a faction or an army, or is a named monster. Each has a main faction, ratings, pools, goals, where they are and with whom, and the source.
- [x] Each being has one id: Strider and Aragorn are `aragorn`. Values that differ between the slices are listed with the one proposed.
- [x] It lists who was left out on purpose, and why.
- [x] The user has reviewed it.

**Drafted (agent), 3 December 2026**, on branch `m5-21`. The document is ready for the user's review, so the last box and the status wait for it.

- **What it holds.** `docs/war-of-the-ring/cast.md`: ten questions with a proposal for each, then 21 factions (the design's 14 and seven more, question 2) and 76 characters (26 from the slices, 50 new), the three companies of two or more, every value that differs between the slices with the one proposed, the 40 places it uses that no slice has, who was left out and why, and what later tickets must know.
- **The shape, for ticket 25's test.** One `### Name (`faction-id`)` section for each faction with members, and "In no faction" for the rest. Each character is a row that starts with the id in backticks. Factions and companies are tables of the same kind.
- **Checked with throwaway scripts**, not kept: ids and names are unique; every leader and everyone in a line of succession is in that faction; all 26 slice characters are there, `strider` as `aragorn`; every rating and pool of theirs is one a slice has; every value that differs between the slices, worked out from the fixtures, is listed with the right values, and nothing that doesn't differ is; every place id is a slice's or in the list of new ones; companies and places agree; the counts in the text are right.
- **Checked in the engine.** The tables as a scenario, on an invented map with no anchors, load and play to 2 March 3019. The effects of a dominated Théoden, of Gríma arguing, of the tree-fellers standing at the eaves and of an army at Edoras were each played on seed 1.
- **Sources.** Appendix B's dates for 3018 and the people it names were checked against a timeline on the web. The other sources (chapters, *Unfinished Tales*, *Letters*) are from memory. Ratings and pools of new characters, and places the books don't give, are estimates and say so.
- **Not settled here.** The place ids wait for ticket 20's list, which wasn't committed when this was. Route preferences for Gandalf, Boromir, Legolas and Gimli wait for the routes (25).
- **Changed by ticket 22, 3 December 2026.** The place ids are the place list's now. There are eleven questions: the new one is where Duinhir and Dervorin start. The list still uses 40 places that no slice has.

**Done (agent), 4 December 2026:** the user accepted every proposal in the document as written, so the last box is ticked and the ticket is done.

- **The document** now reads as the decided plan that ticket 25 builds from. "Questions for you" became "What the review decided": each of the eleven questions with the answer it now has, in a sentence or two, dated 4 December 2026. The lines on how to review it say it was reviewed. Two sentences that waited on an answer now state it: the danger weight and leanings of Gandalf, Boromir, Legolas and Gimli, and question 3's Théoden in what ticket 23 must know. The tables, their "Proposed" columns among them, are unchanged.
- **Ticket 25's test** reads the same shape as before: the factions' and characters' tables and headings didn't change.
- **Théoden starts free**, so ticket 12's open finding, the `joinCompany` crash on a dominated character, shouldn't arise in 27. It isn't settled here.
- The suite wasn't run, since nothing but documents changed.
