# 27: Anchors, items and verdicts

**Part:** 5C

**What to build:** The reviewed anchors are scenario data, one file per arc, with the Ring's effects and the war's two verdicts (spec, "Anchors", "Verdicts and tuning").

**Blocked by:** 23, 26, 31

**Status:** done

- [x] Every anchor is as reviewed, with its arc, source, hinge flag and what it follows.
- [x] The Ring has its drain, worn, lure, claim, restricted destruction, bound and returned-to-maker effects, and corrupts to Sauron's side.
- [x] The Ring destroyed decides for the Free Peoples' side, and the Ring held by Sauron for his. A test plays each.
- [x] A batch says how often each anchor rolls and fires, and the Done section says which never roll, and why.

**Done (agent), 4 December 2026:**

- **The data**, written from the accepted `docs/war-of-the-ring/anchors.md` by a throwaway script, and read back by the tests:
  - `data/scenarios/war-of-the-ring/anchors/`: one file for each arc, `{ "arc": ..., "anchors": [...] }`, listed last in `scenario.json`'s `files` in the document's order: `the-road-to-rivendell.json` (16), `the-ring-taken.json` (11), `the-war-in-rohan.json` (10) and `the-ents.json` (6). That's 43 anchors, 10 of them hinges, each in the order of its arc's tables, so a miss stands right after its hinge, with its name, probability, hinge flag, `follows`, source (the document's, without the "New" that says something of the document), preconditions, effects and a sentence of our own. The ten alike are written out. Every hunt an anchor gives has the goal to reach `barad-dur` at 0.1 beside it. The sentences are the slices' where the document keeps them, and new ones for the seven it names and the new anchors. An anchor for a meeting of friends says so in its own sentence (`strider-joins-at-bree`, `glorfindels-ride`, `three-hunters-meet-gandalf`), since ticket 32's settings write no sightings of friends.
  - `items.json`: the One Ring as "The Ring" proposes it: held by Frodo, made by Sauron, corrupting to `shadow`, with `drain` 0.3, `claim` at will 0, `worn` (stealth +5, 5 more will a day, Mordor sees the wearer by 5), `lure` 4 within a day, `restrictedDestruction` at `sammath-naur`, `bound` (Sauron and the Nine, and Mordor's armies lose 60 morale) and `returnedToMaker` (Mordor's armies +10 morale, and a point of hope a day from everyone on a side hostile to his).
  - `factions.json`: Mordor believes from the first day that Frodo holds the Ring, as on the Road.
  - `scenario.json`: the templates the anchors and the Ring need (`armyRemoved`, `itemTaken`, `corrupted`, `claim`, `worn`, `lureAttempt`, `gaveUp`, `restored`, `boundKilled`, `boundMoraleLost`, `returnedToMaker`, `effectSkipped`); `fate`, with a budget of 12 and the odds price (2 a point, at most 4 on a hinge, 1.5 times for points that stood 30 days, and `"withdrawal": { "returns": 0.5 }`); and the two `verdicts`: `the-ring-destroyed` for `free-peoples` (`itemDestruction`), then `the-ring-back-with-sauron` for `shadow` (`heldBy` Sauron). Ticket 32's `detection` line is as it merged.
  - **Where the data departs from the document, the document now says so.** The ten alike for the Ring at Barad-dûr have distinct names, "The Ring comes to Barad-dûr with the Witch-king", "with Khamûl", "with the second Black Rider" and so on to "with Frodo", each bearer as the cast names them with a small "the", where the list had one name for all ten. None follows another, since each is one way the Ring comes there and not what comes after the first. And `gandalf-heals-theoden` gives Éomer 20 hope as it frees him, since he may have given up by then, and one freed with no hope gives up again that evening.
- **Ticket 23's trial notes.** The Ring's maker, `bound`, `returnedToMaker` and `restrictedDestruction` are in, and the verdicts use `itemDestruction` and `heldBy`. For Éomer's hope, see above. Théoden starts free, so the heal raises his pools without a `changeState`. If he has given up before Gandalf comes, it can't bring him back: raising hope restores no one, and a `changeState` to active would be skipped, with a line, in every war where he hasn't given up. No anchor destroys the Ring yet. For the arc of Mordor, Gollum's anchor has to destroy the Ring before it kills its holder, since a killed holder's items go to the first companion who acts (`ItemHolders.TakeFrom`).
- **Which anchors never roll, and why** (`batch` of 1,000, seeds 1 to 1,000, runs stopped at their verdicts):
  - `three-hunters-meet-gandalf`, `gandalf-heals-theoden`, `gandalf-seeks-erkenbrand` and `dawn-at-the-hornburg`: nothing brings Gandalf, Aragorn, Legolas and Gimli to the edge of Fangorn, so the meeting never rolls and the three that follow from it can't. `eomer-arrested`: Éomer holds Aldburg with his riders and never comes to Edoras, where Gríma is.
  - All six of the Ents': Merry and Pippin never come to Treebeard at Derndingle, so `felling-at-the-eaves` and `entmoot-turns-away` never roll. Fangorn stays neutral, so `ents-march` can't roll, and with it neither can `ents-break-isengard`, `huorns-gather` or `huorns-swallow-the-host`. Both gaps belong to the arc of the Breaking, as the review expected ("Which can roll now"). A test pins these eleven.
  - `the-ring-comes-to-barad-dur-black-rider-7` and `-8` can roll, but didn't in 1,000: the first of a winning company who acts takes the Ring, and they ride last in the Witch-king's. The fifth and sixth took it 3 times.
  - Every other anchor rolled. `dunlendings-called` and the rest of Rohan's roll only in the 627 runs still going on 22 February. `hornburg-stormed`, a 2% long shot, fired in 12 of its 611 rolls. The Hornburg fell anyway in all 611, with no one to relieve it.
- **How often Frodo reaches Rivendell:** with the Ring on his side, in 626 of 1,000 runs (62.6%), and in 629 of seeds 1,001 to 2,000 (62.9%). That's counted by `the-nine-go-home`, which needs just that and always fires. The flood at the Ford comes in 34.7%. Ticket 29 tunes it.
- **How the war is decided:** for the Shadow in 987 of 1,000 (981 of the second thousand), never for the Free Peoples, and undecided in 13 (19).
  - The Nine bring the Ring to Barad-dûr in 374 (the Witch-king 145, the second Rider 167, Khamûl 36, the rest 26), all but one before 22 February.
  - In the other 613, Frodo's will runs out. It starts at 85, loses 30 to the wound and gains 20 from the healing, so at 0.3 a day it's spent about the start of June 3019. He claims the Ring, `frodo-turned` sends him to Barad-dûr, and Sauron has it in July (seed 1: claimed 1 June, verdict 6 July). Then everyone on the Free Peoples' side loses a point of hope a day and gives up by October, and the ending rule declares for the Shadow in January 3020.
  - In the undecided runs someone else holds the Ring and has claimed it, and no anchor sends anyone but Frodo or one of the Nine to Barad-dûr. In seeds 1 to 300: Sam, then Aragorn (21); Pippin (64, 300); Erkenbrand (165); and in 255 it passes from Pippin through Elrohir, Arwen and Bilbo to Elladan. In 300 the four hobbits take it from each other for months, and Pippin claims it again each time it comes back to him.
  - The review's trial had `frodo-turned` never and Sauron's verdict in 22 of 100 because it stopped on 25 March.
- **Other counts of the batch:** the Fords of Isen are taken in 60.2% of runs and the Hornburg in 61.1%. Théodred's riders, the Hornburg's garrison and the guards of the Fords are broken in 61.1%, and Erkenbrand's riders in 57.6%. No faction changes side. The Dúnedain's leader is succeeded in 6.8%, when Aragorn falls on the Road. No run met ticket 12's crash in `joinCompany`, in 2,000 runs to the verdict and 1,000 to the ending.
- **How long it takes**, in Release on this machine: `lotr-tactics run` plays seed 1 on to its ending, 13 January 3020, in 0.9 s, about what the CLI takes to start (`help` alone takes about 1 s). `batch` of 1,000 to their verdicts takes 10 to 12 s in one process and 6 s in eight. With `--aftermath`, every run plays to its ending (most a year and four months, a few nearly three years), and that takes 16 s in one process.
- **Tests** (`T/WarOfTheRing/`):
  - `AnchorsList` reads anchors.md: each arc's "At a glance" and "What each needs and does" rows, with the ten alike written out for their bearers, and "The Ring"'s table. It fails on a row it can't read.
  - `WarOfTheRingAnchorTests` (3):
    - The anchors are the review's, by arc in its order, with name, chance, hinge, follows and source.
    - Every id the review names in what an anchor needs is in its preconditions, and every one it names in what an anchor does is in its effects, with every amount. The dates an anchor needs are its date windows.
    - A batch of seeds 1 to 100 tallies the anchors in order, and the eleven above never roll.
  - `WarOfTheRingRingTests` (6):
    - The Ring has the review's values, corrupts to `shadow` and starts with Frodo.
    - Mordor alone believes Frodo holds it.
    - Fate has its budget and price.
    - The Ring destroyed at Sammath Naur decides the war for the Free Peoples, with Sauron and the Nine dead and Mordor's armies at 60 less morale.
    - The same anchor with Frodo in Hobbiton comes to nothing, with a line.
    - The Ring given to the Witch-king at Barad-dûr reaches Sauron by the war's own anchor the same evening. That decides for the Shadow, raises Mordor's armies 10 and drains Elrond's hope a point a day.
    - Two anchors written in the test itself (`WarOfTheRing.WithAnchorsFirst`) put the Ring where milestone 5's anchors can't.
  - The tests failed on data changed for the purpose and then put back: a drain of 0.4, a bound loss of 50, the Ford's chance at 90%, `frodo-healed` without what it follows, Mordor without its belief, destruction at Barad-dûr, and the Shadow's verdict for the Witch-king.
  - `WarOfTheRingMonthTests` and `WarOfTheRingThreeMonthsTests` play the cast and armies alone, which is what they were written for. That's `WarOfTheRing.CastAndArmies`: the war without the anchor files, `items.json`, the verdicts and Mordor's belief. Ticket 32's control in the month tests plays the same scenario without its sighting settings (`CastAndArmiesWith`).
- **Docs.** anchors.md, as above. Design §16 says the War of the Ring's anchors and the Ring's values are in its scenario data.
- **Wheel of Time check:** nothing generic was built, only content and its tests.
- **Expected files changed:** none. No slice file and nothing of the Ember War changed.
- **Merge.** `m5-one-world` moved to 932f1cb with ticket 32. `WarOfTheRing.cs` conflicted, since both branches added `With`. I kept one, with both reasons in its comment. The month's sightings test and its control now play the cast and armies alone.
- **Checks**, after the merge:
  - Release build with 0 warnings.
  - `dotnet test`: 2,428 passed, none skipped or failed (2,419 at the integration tip), the speed checks among them.
  - `baseline/compare-slices.sh` with 100 seeds and batches of 1,000: 900 runs and 9 batches, none differ.
  - The web checks weren't run, since nothing they read changed: the web serves the slices and the Ember War, not `data/scenarios/war-of-the-ring/`.
  - The batch's report is the same before and after the merge. Seed 1's chronicle now has 44 sightings in 481 lines, where it had 3,688 lines before ticket 32.
- **For later tickets:**
  - 28: the scenario lists 24 files. Fate's panel has 43 anchors, ten of them hinges, and the Road's first four roll between 24 and 29 September. Most runs stop at Sauron's verdict, more than a third of them before February 3019.
  - 29: the Road's shares are above (62.6% and 62.9%). Without the missing arcs the war ends with Sauron's verdict in nearly every run, by the Nine or by Frodo's will running out. A run stays undecided for years when someone else has claimed the Ring, and the hobbits can pass it between them for months. The chronicle writes names that begin with "The" in the middle of a sentence ("Sam takes the One Ring from The Witch-king", "Word comes from The Witch-king's riders"), as ticket 25's lines do. The user will see it in seed 1's chronicle.
  - Later arcs:
    - The arc of the Breaking lets the eleven anchors above roll.
    - An anchor that frees someone who may have given up must raise their hope too.
    - Théoden's healing can't bring him back from despair.
    - Gollum's anchor must destroy the Ring before it kills its holder.
  - Anyone changing the anchors or the Ring: change anchors.md and the data together. The tests read its tables (`## Arc: <name>` with `### At a glance` and `### What each needs and does`, and `## The Ring`), so a rewrite of the prose touches nothing.
