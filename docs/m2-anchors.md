# Milestone 2 anchors, for review

The anchors of the Helm's Deep scenario, `tests/LotrTactics.Tests/Fixtures/helms-deep/scenarios/helms-deep.json`, are where the slice's feel lives (design §13), so they are listed here for review, as milestone 1's are in [m1-anchors.md](m1-anchors.md). Each one rolls once, on the first day all its preconditions hold, and fires if its draw falls below its probability (design §4). Preconditions on the war (a battle at a place, an army at a place, who owns a place) are checked at the end of the day, after the day's battles. Fate shifts an anchor's probability at 1 point per 10 percentage points, from a budget of 12.

Each anchor's starting probability is the one every run starts from, before Fate moves it. The user approved the first choices on 1 December 2026 as the starting point for tuning, and ticket 16 raised the Huorns, the dawn arrival and the swallowing from 90% to 95% to meet the target shares agreed that day ([m2-tuning.md](m2-tuning.md)). A test (`HelmsDeepAnchorReviewListTests`) checks that this list names every anchor in the scenario's order, with its preconditions, its starting probability, the anchors it depends on and its canonical basis, so change both together.

The dates come from Appendix B for March 3019: on the 2nd the Rohirrim ride west from Edoras and Erkenbrand is beaten at the second battle of the Fords of Isen; on the 3rd Théoden falls back on Helm's Deep and the battle of the Hornburg begins; on the 4th Théoden and Gandalf leave the Deep for Isengard. The story in *The Two Towers* fills in the night of the 3rd and the dawn of the 4th.

## The war in brief

The anchors lean on what the armies and companies do by themselves, so here is what drives them (ticket 14 has the details).

- **Isengard's host**, the Uruk-hai (7,000) and the Dunlendings (3,000), marches from Isengard on 2 March to take the Hornburg. It reaches the Fords of Isen that evening and the Hornburg on the 3rd.
- **Erkenbrand's Westfold riders** (1,000) hold the Fords. Outnumbered ten to one, they almost always break in the first round on 2 March, usually in a rout, which leaves Erkenbrand standing alone at the Fords; in about one run in twenty they fall back instead, and he goes with them.
- **Théoden's éoreds** (1,000) ride from Edoras with the king's company (Théoden, Éomer, Aragorn, Legolas, Gimli, Háma and Gandalf) and reach the Hornburg on the 3rd, just ahead of the host. **The Hornburg's garrison** (1,000, under Gamling) is already there.
- **The siege**: the Hornburg's walls divide the defenders' losses by 3, but the host is five times their number. Left to itself the siege lasts three to five days, and the Hornburg falls in every run ([ticket 14](../.scratch/m2-helms-deep/issues/14-helms-deep-scenario-cast-armies-and-end-conditions.md)). Nothing in the battle rules breaks the host, so the Hornburg holds only if the anchors bring help and the Huorns.
- **Fangorn** is a fourth faction, on the good side, with no characters. The Huorns are its army. Keeping them apart from Rohan and the Free Peoples means their coming is known to no one until it matters.

## 1. The second battle of the Fords of Isen (`second-battle-of-the-fords`)

- **Preconditions:** a battle is fought at the Fords of Isen, Erkenbrand is there and free, on or before 2 March 3019.
- **Starting probability:** 95%
- **Effects:**
  - Erkenbrand is moved to the Westfold.
  - Erkenbrand's goal becomes holding the Westfold, so he stays there rather than riding on to the Hornburg.
- **Depends on:** nothing.
- **Canonical basis:** Appendix B puts the second battle of the Fords on 2 March, with Erkenbrand defeated. In the story his riders were scattered; he gathered what men he could and made for Helm's Deep, but the host got between him and the Deep and he was left in the hills of the Westfold.
- **Who learns of it:** Rohan.

The anchor rolls at the end of 2 March, after the battle's round, so it does not decide the battle itself: the battle rules already break the riders. What it decides is where Erkenbrand goes. If it fires, he is cut off in the Westfold, where Gandalf can find him (anchor 2). If it misses, or he fell back with his riders, or he fell at the Fords, he rides on to the Hornburg the next day, and there is no one for Gandalf to seek. It rolled in 88% of runs over seeds 1 to 1,000.

## 2. Gandalf leaves the king to seek Erkenbrand (`gandalf-seeks-erkenbrand`)

- **Preconditions:** `second-battle-of-the-fords` has fired, Erkenbrand is in the Westfold, on or after 3 March 3019.
- **Starting probability:** 95%
- **Effects:**
  - Gandalf leaves the king's company and joins Erkenbrand's.
  - Gandalf's goal becomes holding the Westfold, with Erkenbrand.
- **Depends on:** `second-battle-of-the-fords`.
- **Canonical basis:** on the ride west, a rider brought the king word that the Fords were lost. Gandalf told Théoden to make for Helm's Deep, and rode off alone on Shadowfax. He found Erkenbrand's scattered men and brought them back.
- **Who learns of it:** Rohan and the Free Peoples.

Erkenbrand's company stands in the Westfold at the start of 3 March, so the anchor takes effect then, before the king's company comes past on its way to the Hornburg. Gandalf therefore takes no part in the first day of the siege, as in the books, and the defenders lose his leadership and his strength until he comes back.

## 3. The Huorns gather at the mouth of the Deeping-coomb (`huorns-gather`)

- **Preconditions:** a battle is fought at the Hornburg.
- **Starting probability:** 95%
- **Effects:**
  - The Huorns, an army of Fangorn 2,000 strong with no leader, appear at Helm's Dike, and hold it.
- **Depends on:** nothing, though the host can only be swallowed (anchor 5) if the Huorns have come.
- **Canonical basis:** in the night of 3 to 4 March, while the host assaulted the Hornburg, the Huorns that had followed it from Isengard filled the mouth of the Deeping-coomb, below Helm's Dike, with a wood that had not been there the evening before.
- **Who learns of it:** Fangorn alone. Neither Rohan nor Isengard knew of the wood until dawn, and they can't sight it from the Hornburg, since a place sees only along its routes, not into the next place.

It rolls at the end of the first day of the siege, which is 3 March in every run. The Huorns' strength is a guess, since the books give none. They stand where a broken host would flee and close the way out of the coomb, but they march nowhere, and the host, bent on the Hornburg, does not go to them. Their part comes in anchor 5.

## 4. Gandalf and Erkenbrand come at dawn (`dawn-at-the-hornburg`)

- **Preconditions:** `gandalf-seeks-erkenbrand` has fired, a battle is fought at the Hornburg, on or after 4 March 3019, and `hornburg-stormed` has not fired.
- **Starting probability:** 95%
- **Effects:**
  - Erkenbrand joins Gandalf's company, if he isn't in it already.
  - Gandalf's and Erkenbrand's goals become protecting the Hornburg.
  - Erkenbrand's footmen, 1,000 men of the Westfold at morale 90, appear at the Hornburg, led by Gandalf, who comes there with his company.
  - Saruman's Uruk-hai and Dunlendings each lose 20 morale.
- **Depends on:** `gandalf-seeks-erkenbrand`, and on `hornburg-stormed` not having fired: help comes only to a keep that still stands.
- **Canonical basis:** at sunrise on 4 March, Gandalf appeared on the ridge above the coomb with Erkenbrand and about a thousand men on foot, and they fell on the host from behind as the king rode out.
- **Who learns of it:** Rohan, the Free Peoples and Isengard.

The army is led by Gandalf rather than Erkenbrand because a character leads at most one army, and Erkenbrand already leads the Westfold riders (though they are gone by now). Gandalf's company carries Erkenbrand with it, so both stand at the Hornburg. The morale loss stands for the host finding itself caught between the walls and a new enemy. It rolls at the end of 4 March, after the siege's second round, and in about 98% of the runs in which Gandalf rode off, the Hornburg is still besieged then.

## 5. The Huorns swallow the broken host (`huorns-swallow-the-host`)

- **Preconditions:** `huorns-gather` and `dawn-at-the-hornburg` have fired, and a battle is fought at the Hornburg.
- **Starting probability:** 95%
- **Effects:**
  - Saruman's Uruk-hai leave the run.
  - Saruman's Dunlendings leave the run.
  - Théoden's and Gandalf's goals become reaching Isengard.
- **Depends on:** `huorns-gather` and `dawn-at-the-hornburg`.
- **Canonical basis:** on the morning of 4 March, the host broke between the king's sally and Erkenbrand's charge and fled down the coomb. The orcs ran into the wood and none came out. The Dunlendings, left behind, surrendered. That afternoon Théoden and Gandalf rode for Isengard.
- **Who learns of it:** Rohan, the Free Peoples and Isengard.

It is listed after the dawn, so it rolls on the same day, 4 March. Once both armies of the host are gone, Isengard's armies are broken and the run ends that day with the Hornburg holding, which is the books' date. The new goals for the king and Gandalf are the books' next step, the ride to Isengard. They also make the anchor known to Rohan and the Free Peoples, since an anchor firing is known only to the factions of the characters and armies it names (ticket 10), and its other effects name only Isengard's armies. A host removed by an anchor is not counted as broken in the batch report, as ticket 05 decided.

If the swallowing misses but help has come, the siege goes on with the host shaken and the defenders reinforced, and it usually lasts until the date cap on 7 March, with the war left undecided.

## 6. The Hornburg is stormed in the night (`hornburg-stormed`)

- **Preconditions:** a battle is fought at the Hornburg, on or before 3 March 3019.
- **Starting probability:** 2%
- **Effects:**
  - The Hornburg's garrison loses 200 men and 50 morale.
  - Théoden's éoreds lose 40 morale.
  - Saruman's Uruk-hai gain 10 morale.
- **Depends on:** nothing, but if it fires, help never comes at dawn (`dawn-at-the-hornburg` needs it not to have fired), so the host is never swallowed.
- **Canonical basis:** none. In the books Saruman's fire did breach the Deeping Wall in the night, and the Hornburg's gate was blasted at dawn, but by then help was at hand and the keep held. A keep stormed and lost before dawn is an event with no canonical basis, which design §3 makes an anchor with a near-zero base probability that Fate can raise. Fate can make it an even chance for 5 of the 12 points.
- **Who learns of it:** Rohan and Isengard.

It rolls at the end of the first day of the siege, 3 March. The morale it costs leaves the garrison too shaken to stand another round and the éoreds close to breaking, so the defenders break in the round of 4 March and the Hornburg falls that evening. Over seeds 1 to 20, with help otherwise certain, it fell on 4 March in every run.

## How the anchors chain

- The Fords (1) put Erkenbrand in the Westfold, where Gandalf (2) can find him. Without both there is no help at dawn.
- The Huorns (3) come on the first night of the siege whatever else happens.
- At dawn on 4 March, help (4) comes if Gandalf rode off and the keep wasn't stormed (6). The host is swallowed (5) only if both the Huorns and the help have come.
- So the Hornburg holds on 4 March only when all of 1, 2, 3, 4 and 5 fire and 6 doesn't. Without the help it falls between 5 and 7 March, as it did before there were anchors. With help but no Huorns, or no swallowing, the siege usually runs on to the date cap.

## What 1,000 seeds give with these values

Seeds 1 to 1,000, with no fate placements (`lotr-tactics batch tests/LotrTactics.Tests/Fixtures/helms-deep/scenarios/helms-deep.json`). The last column is how often the anchor fired in the runs where it rolled.

| Anchor | Rolled | Fired | Fired when rolled |
| --- | --- | --- | --- |
| The second battle of the Fords of Isen | 87.9% | 82.6% | 94.0% |
| Gandalf leaves the king to seek Erkenbrand | 82.6% | 78.3% | 94.8% |
| The Huorns gather at the mouth of the Deeping-coomb | 100.0% | 94.0% | 94.0% |
| Gandalf and Erkenbrand come at dawn | 76.6% | 74.2% | 96.9% |
| The Huorns swallow the broken host | 69.7% | 65.3% | 93.7% |
| The Hornburg is stormed in the night | 100.0% | 2.0% | 2.0% |

The Hornburg holds in 65.3% of runs, falls in 25.8% and is left undecided at the date cap in 8.9%. Seeds 1,001 to 2,000 give 67.3%, 26.2% and 6.5%. Isengard takes the Fords of Isen in 99.6% of runs and the Hornburg in 25.8%. The Westfold riders break in every run, the Hornburg's garrison in 40.9% and the éoreds in 28.5%; the host is never broken by battle, only removed by the Huorns.

Fate's placements move the outcome a long way, over the same seeds:

| Placement | Cost | Holds | Falls | Undecided |
| --- | --- | --- | --- | --- |
| None | 0 | 65.3% | 25.8% | 8.9% |
| The Huorns +10 (certain) | 1 | 69.5% | 25.8% | 4.7% |
| The Huorns −50 | 5 | 30.7% | 25.8% | 43.5% |
| The Huorns −100 (never) | 10 | 0.0% | 25.8% | 74.2% |
| Help at dawn +10 (certain) | 1 | 67.4% | 23.4% | 9.2% |
| Help at dawn −50 | 5 | 30.4% | 65.0% | 4.6% |
| Help at dawn −100 (never) | 10 | 0.0% | 100.0% | 0.0% |
| The storming +50 | 5 | 30.6% | 64.4% | 5.0% |

## Notes from tuning (ticket 16)

- The canonical chain needs five anchors to fire, so the starting probabilities are high (95%). The biggest leak is still anchor 1 never rolling (12% of runs): the Westfold riders fall back from the Fords instead of routing, taking Erkenbrand with them, or Erkenbrand falls there. Ticket 16 left it, since it is the war going differently by itself, not a flaw.
- The share left undecided comes from runs where help came but the host was not swallowed: the battle rules alone never break the host, and the reinforced defenders hold out to 7 March.
- The Huorns' strength (2,000), the footmen's (1,000, morale 90) and the morale effects (20 on the host at dawn; 50, 40 and 10 for the storming) are unchanged: tuning showed that none of them moves the endings (see [m2-tuning.md](m2-tuning.md)).
