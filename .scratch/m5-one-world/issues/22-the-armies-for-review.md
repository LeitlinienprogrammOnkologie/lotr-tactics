# 22: The armies, for review

**Part:** 5C

**What to build:** `docs/war-of-the-ring/armies.md` lists every army and owned place on 23 September 3018 for the user's review (P11).

**Blocked by:** 20, 21

**Status:** done

- [x] Every army with its faction, strength, morale, pace, home and goal. Canon's numbers have their source, and estimates say so.
- [x] Unroused forces, such as the Ents, the Huorns and the éoreds, hold their homes.
- [x] Every owned place, with its owner and fortifications.
- [x] The user has reviewed it.

**Drafted (agent), 3 December 2026**, on branch `m5-22`. The document is ready for the user's review, so the last box and the status wait for it.

- **What it holds.** `docs/war-of-the-ring/armies.md`: ten questions with a proposal for each, what changes if the user answers the place list's or the cast's questions differently, 48 armies of 17 factions (ten from the slices), 93 owned places (35 of them fortified) and the 49 without an owner, every value that differs from the slices, the marches the anchors will need with their days, what the numbers give in trials, who was left out and why, and what later tickets must know.
- **The place ids in the cast.** `cast.md` now uses the place list's: `eagles-eyrie`, `moria-west-gate` and `dunharrow`, which Harrowdale is part of. The vales of the Morthond and the Ringló have no place of their own, so Duinhir starts at `tarlangs-neck` and Dervorin at `ethring`. That is the cast's new question 11.
- **Everyone holds home**, at weight 4, not the slices' 1. At 1, small armies left home when a great host marched.
- **Checked with throwaway scripts**, not kept:
  - Ids and names are unique, and no army is named as a company. Every faction and leader is in the cast, and a leader starts alone at the army's home and leads only that army. No enemy starts beside an army.
  - Each army's home is its own faction's place, except `erech`, which is Gondor's while the Dead stand there.
  - Each of the 142 places is in exactly one of the three tables.
  - The slices' values, worked out from the fixtures, are the ones marked "slice", and what differs is listed with the right values.
  - The 33 marches' days are the trial map's. The counts in the text are right, and there are no coordinates.
  - The cast's own check from ticket 21 passes on the changed `cast.md`.
- **Checked in the engine.** The three lists as a scenario on ticket 20's trial map, with no anchors, load and play to 25 March 3019 over ten seeds. No army leaves home, loses a man, is sighted or takes a place. 14 trials of 60 runs each show what the strengths give.
- **Sources.** The books' numbers are from memory. Most were checked against pages that cite them, linked in the document. Each southern fief's own number could only be checked as a sum. Tolkien Gateway refuses automated reading and wasn't used. I found no number for Uglúk's band, so it's an estimate.
- The suite wasn't run, since nothing but documents changed.
- **For later tickets**, in full at the end of the document:
  - 23: orders in steps, since armies fight and take places only where they end a day. The Dunlendings are called by 24 February, and the Huorns a day after Saruman's host. No anchor can call a leader away from an army. Théodred's anchor must break the 1,700 men the slices didn't have. No army stands at `edoras` until Gríma is gone. Armies can't take prisoners, so none stands at `cirith-ungol`.
  - 25, 26: army names read as plurals. The order of the armies decides who takes a place.
  - 29: the armies cost next to nothing while they hold their homes.

**Done (agent), 4 December 2026:** the user accepted every proposal in the document as written, so the last box is ticked and the ticket is done.

- **The document** now reads as the decided plan that ticket 26 builds from. "Questions for you" became "What the review decided": each of the ten questions with the answer it now has, in a sentence or two, dated 4 December 2026. "If you answer the other lists differently" is gone, as every answer it weighed went the other way, and so are the lines on how to review it.
- **One line of that table was about the plan as decided**, and moved into question 4's answer: the Variags of Khand count with the Easterlings, in `easterling-axemen` at `rhun`, though the place list first had them muster at Harad. The place list's question 5 now says so too.
- The armies' and owned places' tables, which ticket 26's test reads, are unchanged.
- The suite wasn't run, since nothing but documents changed.
