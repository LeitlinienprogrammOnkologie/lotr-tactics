# Milestone 3 anchors, for review

The anchors of the Rohan and the Ents scenario, `tests/LotrTactics.Tests/Fixtures/rohan-and-the-ents/scenarios/rohan-and-the-ents.json`, are where the slice's feel lives (design §13), so they are listed here for review, as milestones 1 and 2's are in [m1-anchors.md](m1-anchors.md) and [m2-anchors.md](m2-anchors.md). Each one rolls once, on the first day all its preconditions hold, and fires if its draw falls below its probability (design §4). Preconditions on the war (a battle at a place, an army at a place, a faction's side) are checked at the end of the day, after the day's battles. An anchor that also needs a character at a place rolls as soon as that character's company stands there about to choose its way, which is the morning for a company that starts the day there. Fate shifts an anchor's probability at 1 point per 10 percentage points, from a budget of 12.

Each anchor's starting probability is the one every run starts from, before Fate moves it. Ticket 11 made the first choices, and ticket 14 tuned them against the milestone's targets, which the user took on 1 December 2026: where it moved one, the anchor's section says from what, and [m3-tuning.md](m3-tuning.md) says why. A test (`RohanAndTheEntsAnchorReviewListTests`) checks that this list names every anchor in the scenario's order, with its preconditions, its starting probability, the anchors it depends on and its canonical basis, so change both together.

The dates come from Appendix B for February and March 3019: on 30 February the Entmoot begins and Éomer meets Aragorn, Legolas and Gimli on the plains; on 1 March Aragorn meets Gandalf the White; on 2 March Gandalf heals Théoden, the Rohirrim ride west, Erkenbrand is beaten at the second battle of the Fords of Isen, the Entmoot ends and the Ents march on Isengard, reaching it that night; on 3 March the battle of the Hornburg begins and the Ents complete the destruction of Isengard; on 4 March Théoden and Gandalf set out from Helm's Deep for Isengard. *The Two Towers* fills in the rest.

## The week in brief

The anchors lean on what the companies, armies and factions do by themselves (ticket 10 has the details).

- **Fangorn** starts neutral at +42. Saruman's tree-fellers at the western eaves harm it by 2 a day, and Merry and Pippin argue at the Entmoot, where a won argument moves it 15 but the Ents' resistance of 9 lets Merry win only about one day in eight and Pippin one in thirteen. From 1 March, one won argument and the felling bring it into the war; neither alone does in most runs. So it comes in on 1 March in about a third of runs, by 2 March in more than four in ten, by the end of the week in about three in four, and never in the rest. Its army, the Ents, and the Huorns come only by anchors, and only once it is on the good side.
- **Rohan** starts good at +80, but Théoden sits dominated by Gríma at Edoras, and Gríma argues there every day. Without Gandalf, Gríma's counsel takes Rohan out of the war within the week; once the king is healed, Gríma flees and the king pulls Rohan back.
- **Saruman's host**, the Uruk-hai (7,000) and the Dunlendings (3,000), holds Isengard until he sends it out, with a garrison of 500 that stays behind.
- **Gandalf** waits at the edge of Fangorn with the three hunters, and Éomer rides home to Edoras, arriving on 1 March.
- **The Westfold's war** is Helm's Deep's once the host marches: the Westfold riders break at the Fords on 2 March, the Hornburg's garrison holds the Hornburg, and the host besieges it from 3 March. Without help, it falls.

## 1. Aragorn, Legolas and Gimli meet Gandalf in Fangorn (`three-hunters-meet-gandalf`)

- **Preconditions:** Gandalf, Aragorn, Legolas and Gimli are all at the edge of Fangorn, on or after 1 March 3019.
- **Starting probability:** 98% (95% in ticket 11)
- **Effects:**
  - Aragorn, Legolas and Gimli join Gandalf's company.
  - Gandalf's goal becomes swaying Rohan, and the three's becomes reaching Edoras, so the four ride there together.
- **Depends on:** nothing, but Gandalf comes to Edoras, and so to heal the king (anchor 4), only if it fires.
- **Canonical basis:** Appendix B, 1 March: Aragorn meets Gandalf the White. In "The White Rider", the three hunters find him in the eaves of Fangorn, and they ride with him for Edoras that day.
- **Who learns of it:** the Free Peoples.

It rolls on the morning of 1 March, while the four stand at the edge of Fangorn, so they set out that day and reach Edoras on the evening of 2 March, the route being two days. Gandalf's goal to sway Rohan leads him to where Rohan's leader is, which is the king at Edoras. If it misses, Gandalf waits in the eaves all week and never comes to heal the king. Ticket 14 raised it from 95%: once the four stand together in the eaves, the meeting is as good as certain, and every miss cost the Hornburg its help at dawn.

## 2. Éomer is arrested at Gríma's word (`eomer-arrested`)

- **Preconditions:** Éomer and Gríma are both at Edoras, and `gandalf-heals-theoden` has not fired.
- **Starting probability:** 90%
- **Effects:**
  - Éomer is subdued, held by Gríma's company.
- **Depends on:** `gandalf-heals-theoden` not having fired: once the king is healed, no one is arrested at Gríma's word.
- **Canonical basis:** in "The King of the Golden Hall", Éomer has been imprisoned at Wormtongue's urging for defying the king's orders and letting the strangers go. Appendix B doesn't date it, but Éomer comes home on 1 March.
- **Who learns of it:** Rohan and Isengard.

It rolls on the evening of 1 March, when Éomer comes to Edoras. A captive of Gríma's company, Éomer makes an escape contest each day, his stealth of 4 against Gríma's perception of 7, about one chance in six, so in some runs he slips away on 2 March before Gandalf comes. While he is held, Gríma argues against Háma (persuasion 4) rather than Éomer (5).

## 3. Saruman's host marches from Isengard (`sarumans-host-marches`)

- **Preconditions:** Saruman's Uruk-hai stand at Isengard, on or after 1 March 3019.
- **Starting probability:** 98% (95% in ticket 11)
- **Effects:**
  - The Uruk-hai's and the Dunlendings' goals become capturing the Hornburg, in place of holding Isengard.
- **Depends on:** nothing.
- **Canonical basis:** Appendix B, 2 March: the second battle of the Fords of Isen, with the host come down from Isengard; on 3 March it besieges the Hornburg. In "Helm's Deep", Saruman has emptied Isengard to send this host against Rohan.
- **Who learns of it:** Isengard alone. Rohan learns of the host when it sees it.

It rolls on the evening of 1 March, so the host marches on 2 March, reaching the Fords that evening and the Hornburg on the 3rd, as in Helm's Deep. Its orders are a new generic effect, `rewriteArmyGoals` (design §4), which rewrites an army's goals where it stands, and is skipped and noted for an army no longer in the run. The armies keep their ids, so everything that names them (the swallowing, the storming, the batch tallies) still does. If it misses, the host holds Isengard all week: the Westfold sees no war, and the Ents find the whole host at Isengard. Ticket 14 raised it from 95%: such a week always runs out of time, and Saruman had emptied Isengard for this.

## 4. Gandalf heals Théoden at Edoras (`gandalf-heals-theoden`)

- **Preconditions:** Gandalf is at Edoras.
- **Starting probability:** 95% (90% in ticket 11)
- **Effects:**
  - Théoden is made active, which frees him from Gríma's hold, and his will and hope rise by 30 and 45, to Helm's Deep's 80 and 75.
  - Éomer is made active, which frees him from Gríma's company if he is still held. Where he was never arrested, or got away, this is skipped and noted.
  - Éomer, Gandalf, Aragorn, Legolas and Gimli join the king's company, where Háma already is.
  - The goals of Théoden, Éomer, Háma, Gandalf, Aragorn, Legolas and Gimli become protecting the Hornburg, as in Helm's Deep.
  - Gríma's goal becomes reaching Isengard.
  - Théoden's éoreds, 1,000 riders at morale 90 and a march pace of 0.75, appear at Edoras, led by Théoden, to protect the Hornburg.
- **Depends on:** nothing named, but Gandalf comes to Edoras only through anchor 1.
- **Canonical basis:** Appendix B, 2 March: Gandalf heals Théoden, and the Rohirrim ride west. In "The King of the Golden Hall", Gandalf breaks Wormtongue's hold, Théoden frees Éomer and leads his riders out that day, and Wormtongue, offered a horse to ride with them, flees towards Isengard.
- **Who learns of it:** Rohan, the Free Peoples and Isengard.

It rolls on the evening of 2 March, when Gandalf's company comes to Edoras; the ride takes the whole day, so it can't be earlier. So the éoreds march on 3 March and reach the Hornburg on 4 March, a day later than in Helm's Deep, where the run starts with them riding out. In the books they rode out on the afternoon of the 2nd; in a run, a day passes before an army added at the end of it marches.

- **The éoreds' goal has a weight of 4, not Helm's Deep's 1.** By 3 March Rohan has seen the host at the Fords, ten times the éoreds' number. At a weight of 1 an army's caution keeps them at Edoras, and so they did in 814 of the 854 runs in which the king was healed (ticket 11's values). At 4, they ride for the Hornburg in nearly every run (844 of 854). The goal says the same thing, more strongly.
- **Gríma isn't caught at Edoras.** The éoreds appear at the end of the day, after the day's battles and overruns. The next morning companies move before armies march, so Gríma leaves Edoras before the éoreds can find him there. Over seeds 1 to 1,000, he was never overrun at Edoras, nor anywhere on his way. He comes to Isengard on 6 March, in the runs still going then, a day later than the books' 5 March (ticket 09 left his flight uncalibrated). Where the Ents hold it by then, they may overrun him: with ticket 14's values he fell in 3.7% of runs and was taken in 1.5%.
- If the king isn't healed, he stays dominated all week, Gríma keeps arguing, no éoreds ride and Gandalf never leaves for Erkenbrand (anchor 7), so the Hornburg falls in most such runs.
- Ticket 14 raised it from 90%: in the books, once Gandalf stands before the king, the healing is all but certain, and it is still the lever Fate pulls to doom or save the Hornburg (lowering it by 50 raises the Hornburg's falls from 28% to 65%).

## 5. The Ents march on Isengard (`ents-march`)

- **Preconditions:** Fangorn is on the good side, Treebeard is at Derndingle, on or after 2 March 3019.
- **Starting probability:** 99% (90% in ticket 11)
- **Effects:**
  - The Ents, an army of Fangorn 3,000 strong at morale 100 and a march pace of 1, appear at Derndingle, led by Treebeard, to capture Isengard.
  - Treebeard leaves his company, so that he marches alone at the Ents' head.
  - Merry and Pippin are left at Derndingle, together.
- **Depends on:** nothing.
- **Canonical basis:** Appendix B, 2 March: the Entmoot ends, and the Ents march on Isengard and reach it at night. In "Treebeard", the Ents come down from Derndingle at the moot's end, booming as they go.
- **Who learns of it:** the Free Peoples and Fangorn.

It rolls when Treebeard's company stands at Derndingle in the morning, the day after Fangorn comes to the good side (its side changes at the end of a day, after the anchors roll). The window from 2 March makes that day the earliest, so the Ents can't march before the books have them. The army marches the day it appears: by the western eaves to Isengard, a day's march, arriving that evening. Over seeds 1 to 1,000 it rolled on 2 March in 314 runs, on 3 March in 119, on 4 March in 92, on 5 March in 82, on 6 March in 72 and on 7 March in 36: the later the Entmoot decides, the later the Ents march, and in the 285 runs where it never did, or the run ended first, they never march. Their strength stands for their might, not their number, which was about fifty: it lets them break Isengard's walls and garrison in a day (ticket 10).

- **Ticket 14 raised it from 90% to 99%.** The question of whether the Ents march is now the Entmoot's, played out by Fangorn's disposition: the felling at the eaves, the hobbits' arguments and the Ents' resistance. Once the moot has come down on the good side, the march follows; at 90% the anchor added a second, blind doubt on top of the moot's.

- **The Ents never stop at the eaves.** An army decides only at the places it stands at, and battles are fought only where armies stand at the end of a day, so the Ents pass the tree-fellers on their way without a fight. Over seeds 1 to 1,000 no battle was ever fought at the eaves, so anchor 8 deals with the fellers.
- **Merry and Pippin follow a day behind.** In the books they ride on Treebeard's shoulders. Here, in his company, they would stand at the battle at Isengard on its first day, where characters at risk in battle make a risk contest each day (milestone 2's rules). With them in his company, Merry fell there in 11.5% of runs and Pippin in 16.6%, against a garrison of 500 (ticket 11's values). Left at Derndingle, their goal to sway Fangorn leads them after Treebeard, and they come to Isengard the next day, usually after the fighting is over: they fell in 2.0% and 1.7% of runs then, and in 0.4% and 0.5% with ticket 14's values, where the Ents march in fewer runs. Treebeard leaves his company first, so that each company's name stays true: his own is "Treebeard", and theirs is "Merry".

## 6. The second battle of the Fords of Isen (`second-battle-of-the-fords`)

- **Preconditions:** a battle is fought at the Fords of Isen, Erkenbrand is there and free, on or before 2 March 3019.
- **Starting probability:** 97% (95% in ticket 11)
- **Effects:**
  - Erkenbrand is moved to the Westfold.
  - Erkenbrand's goal becomes holding the Westfold, so he stays there rather than riding on to the Hornburg.
- **Depends on:** nothing, but there is a battle at the Fords only if the host marched (anchor 3).
- **Canonical basis:** Appendix B puts the second battle of the Fords on 2 March, with Erkenbrand defeated. In the story his riders were scattered, and he gathered what men he could but was cut off from the Deep in the hills of the Westfold.
- **Who learns of it:** Rohan.

Helm's Deep's anchor. It rolls at the end of 2 March, after the battle's round, and decides where Erkenbrand goes, not the battle itself. It rolled in 85.3% of runs over seeds 1 to 1,000: in the rest, Erkenbrand fell at the Fords or fell back from them with his riders, or the host never came. Ticket 14 raised it from 95%, with anchors 7 and 10, the chain that brings help at dawn: the doubt at the Fords is the battle's own, which leaves Erkenbrand there to be cut off in about seven runs in eight, and the chain behind it needs no more.

## 7. Gandalf leaves the king to seek Erkenbrand (`gandalf-seeks-erkenbrand`)

- **Preconditions:** `gandalf-heals-theoden` and `second-battle-of-the-fords` have fired, Erkenbrand is in the Westfold, on or after 3 March 3019.
- **Starting probability:** 97% (95% in ticket 11)
- **Effects:**
  - Gandalf leaves the king's company and joins Erkenbrand's.
  - Gandalf's goal becomes holding the Westfold, with Erkenbrand.
- **Depends on:** `gandalf-heals-theoden` and `second-battle-of-the-fords`.
- **Canonical basis:** on the ride west, a rider brought the king word that the Fords were lost. Gandalf told Théoden to make for Helm's Deep, and rode off alone on Shadowfax. He found Erkenbrand's scattered men and brought them back.
- **Who learns of it:** Rohan and the Free Peoples.

Helm's Deep's anchor, which now also needs the king to have been healed: Gandalf leaves the king on the ride west, and there is no ride without the healing. So without the healing no help comes at dawn, and the Hornburg falls in most runs, which is what makes Fate's lever on the healing move the Hornburg's fate (spec "Targets"). It rolls on the morning of 3 March, while Erkenbrand's company stands in the Westfold, and takes Gandalf from the king's company, which is still on the road from Edoras. Ticket 14 raised it from 95%, with anchors 6 and 10.

## 8. The Ents break Isengard (`ents-break-isengard`)

- **Preconditions:** `sarumans-host-marches` has fired, the Ents stand at Isengard, and a battle is fought there.
- **Starting probability:** 99% (95% in ticket 11)
- **Effects:**
  - The garrison of Isengard leaves the run.
  - Saruman's tree-fellers leave the run.
  - Treebeard's goal becomes holding Isengard.
- **Depends on:** `sarumans-host-marches`: the Ents finish an Isengard its host has left.
- **Canonical basis:** Appendix B, 3 March: the Ents complete the destruction of Isengard, which they fell on in the night of the 2nd. In "Flotsam and Jetsam", the Ents break the walls, drown the pits with the Isen, and destroy the Orcs left behind, while Saruman shuts himself in Orthanc, which they can't break, and Treebeard sets a watch on it.
- **Who learns of it:** Isengard and Fangorn.

It rolls at the end of the Ents' first day at Isengard, which is the day they march: over seeds 1 to 1,000, on 2 March in 308 runs, on 3 March in 115, and later in 273 more. The end of the week in the books, Isengard's armies all broken (the `isengard-broken` end condition), needs the garrison and the fellers gone as well as the host, and an army that breaks and retreats stays in the run. So this anchor removes whatever is left of the garrison, and the fellers too, since the Ents passed them without a fight (anchor 5). Its text says the fellers were trodden down as the Ents passed. If the host never marched, the Ents meet all of it at Isengard, and the anchor never rolls.

**Saruman stays, active, in Isengard, by his own goal of holding it.** The alternative was to make him subdued, held by Treebeard's company. But a captive makes an escape contest every day, his stealth of 6 against Treebeard's perception of 8, about one chance in four. Tried over seeds 1 to 1,000, Saruman then got out of the Ents' hands in about 45% of the runs in which he was taken, mostly before the week ended, which the books never have. Staying, he isn't held, and the anchor's text says only that nothing is left standing in Isengard but Orthanc. The cost is that while the Ents hold Isengard, he is a lone character of Isengard where an army of the other side stands, so each day he is overrun unless he slips away. He fell in 12.4% of runs and was taken in 1.3% with ticket 11's values, about half of it in the battle's first round, before the anchor rolls, which no effect could prevent; with ticket 14's, where the Ents come to Isengard less often, he fell in 8.3% and was taken in 0.5%.

Ticket 14 raised it from 95%, with anchors 5, 9 and 11: once the Ents stand in Isengard in their wrath, its fall is all but certain, and the doubt over whether they come at all belongs to the Entmoot.

## 9. The Huorns gather at the mouth of the Deeping-coomb (`huorns-gather`)

- **Preconditions:** a battle is fought at the Hornburg, and Fangorn is on the good side.
- **Starting probability:** 99% (95% in ticket 11)
- **Effects:**
  - The Huorns, an army of Fangorn 2,000 strong with no leader, appear at Helm's Dike, and hold it.
- **Depends on:** nothing, though the host can only be swallowed (anchor 11) if the Huorns have come.
- **Canonical basis:** in the night of 3 to 4 March, while the host assaulted the Hornburg, the Huorns that had come from Fangorn behind it filled the mouth of the Deeping-coomb, below Helm's Dike, with a wood that had not been there the evening before.
- **Who learns of it:** Fangorn alone.

Helm's Deep's anchor, which now also needs Fangorn on the good side: the Huorns come only if the Ents have been roused. It rolls at the end of the first day of the siege, 3 March, in runs where Fangorn is on the good side by then (425 of seeds 1 to 1,000). Where Fangorn comes in later, it rolls on the first day after that while the siege still goes on (272 more). Ticket 14 raised it from 95%: in Helm's Deep that 95% also stood for the Entmoot, which that slice doesn't play; here the Entmoot is played, and the Huorns need Fangorn on the good side, so the anchor keeps only a sliver of doubt.

## 10. Gandalf and Erkenbrand come at dawn (`dawn-at-the-hornburg`)

- **Preconditions:** `gandalf-seeks-erkenbrand` has fired, a battle is fought at the Hornburg, on or after 4 March 3019, and `hornburg-stormed` has not fired.
- **Starting probability:** 97% (95% in ticket 11)
- **Effects:**
  - Erkenbrand joins Gandalf's company, if he isn't in it already.
  - Gandalf's and Erkenbrand's goals become protecting the Hornburg.
  - Erkenbrand's footmen, 1,000 men of the Westfold at morale 90, appear at the Hornburg, led by Gandalf, who comes there with his company.
  - Saruman's Uruk-hai and Dunlendings each lose 20 morale.
- **Depends on:** `gandalf-seeks-erkenbrand`, and on `hornburg-stormed` not having fired.
- **Canonical basis:** at sunrise on 4 March, Gandalf appeared on the ridge above the coomb with Erkenbrand and about a thousand men on foot, and they fell on the host from behind as the king rode out.
- **Who learns of it:** Rohan, the Free Peoples and Isengard.

Helm's Deep's anchor. The éoreds come to the Hornburg on 4 March, the same day, so the dawn often finds them there. Ticket 14 raised it from 95%, with anchors 6 and 7.

## 11. The Huorns swallow the broken host (`huorns-swallow-the-host`)

- **Preconditions:** `huorns-gather` and `dawn-at-the-hornburg` have fired, and a battle is fought at the Hornburg.
- **Starting probability:** 99% (95% in ticket 11)
- **Effects:**
  - Saruman's Uruk-hai leave the run.
  - Saruman's Dunlendings leave the run.
  - Théoden's and Gandalf's goals become reaching Isengard.
- **Depends on:** `huorns-gather` and `dawn-at-the-hornburg`.
- **Canonical basis:** on the morning of 4 March, the host broke between the king's sally and Erkenbrand's charge and fled down the coomb into the wood, and none came out. The Dunlendings surrendered. That afternoon Théoden and Gandalf rode for Isengard.
- **Who learns of it:** Rohan, the Free Peoples and Isengard.

Helm's Deep's anchor. It rolls on the same day as the dawn, 4 March, where the Huorns have come by then, and otherwise on the day they come. If the Ents have broken Isengard by then (anchor 8), Isengard's armies are all gone and the run ends that day, `isengard-broken`, the books' end of the week. If they haven't, the run goes on until they do or the date cap comes. Ticket 14 raised it from 95%, with anchors 5, 8 and 9.

## 12. The Hornburg is stormed in the night (`hornburg-stormed`)

- **Preconditions:** a battle is fought at the Hornburg, on or before 3 March 3019.
- **Starting probability:** 2%
- **Effects:**
  - The Hornburg's garrison loses 200 men and 50 morale.
  - Théoden's éoreds lose 40 morale. In runs where the king was never healed there are no éoreds, so this is skipped and noted.
  - Saruman's Uruk-hai gain 10 morale.
- **Depends on:** nothing, but if it fires, help never comes at dawn (`dawn-at-the-hornburg` needs it not to have fired), so the host is never swallowed.
- **Canonical basis:** none. In the books Saruman's fire breached the Deeping Wall in the night and the gate was blasted at dawn, but by then help was at hand and the keep held. A keep stormed and lost before dawn has no canonical basis, which design §3 makes an anchor with a near-zero probability that Fate can raise.
- **Who learns of it:** Rohan and Isengard.

Helm's Deep's anchor, unchanged. The éoreds are still on the road on the night of 3 March, but the loss of heart reaches them all the same.

## 13. The Entmoot turns away from war (`entmoot-turns-away`)

- **Preconditions:** Treebeard is at Derndingle, Fangorn holds to no side, on or after 1 March 3019.
- **Starting probability:** 2%
- **Effects:**
  - Fangorn's disposition falls by 40.
- **Depends on:** nothing.
- **Canonical basis:** none. In the books the Entmoot ended in wrath on 2 March, after three days. An Entmoot that talks itself out of the war has no canonical basis, so it starts near zero for Fate to raise (design §3), and it is the slice's anchor that shifts a disposition.
- **Who learns of it:** Fangorn alone.

It rolls on the morning of 1 March, the moot's second day, in nearly every run: only where both hobbits won their arguments on 30 February (about one run in a hundred) is Fangorn on a side by then. Firing, it sets Fangorn about 40 points back towards indifference, near +4, or +19 where a hobbit won on the first day, from where the hobbits need three or four more winning arguments to bring it to the good side again. So the Ents seldom march at all, and hardly ever before 6 March. Made certain, it left Fangorn on the good side at the end of the week in 18.3% of runs (77.0% as it stands), the Huorns came in 12.6% and Isengard's armies were broken in 11.4% (64.5%, 32.4% and 22.3% with ticket 11's values). So raising it is a strong lever on the Entmoot: +50, five of Fate's 12 points, takes Fangorn's good ending from 77.0% to 46.7%.

## How the anchors chain

- The meeting (1) sends Gandalf to Edoras, where he heals the king (4). Without both, Théoden stays under Gríma's hold, no éoreds ride, and Gandalf never leaves the king for Erkenbrand (7).
- The host marches (3) only if Saruman sends it. Without it, there is no war in the Westfold and the Ents meet the whole host at Isengard, so nothing that follows rolls.
- At the Fords (6) Erkenbrand is cut off in the Westfold, where Gandalf, if he healed the king, finds him (7). Without both there is no help at dawn (10).
- Fangorn's side is the Entmoot's verdict, and in about one run in four the week ends without one. Once it is good, the Ents march (5) and break Isengard (8), and the Huorns gather at the Hornburg (9). Turned away (13), Fangorn seldom comes in at all.
- At dawn on 4 March, help comes (10) if Gandalf rode off and the keep wasn't stormed (12). The host is swallowed (11) only if both the Huorns and the help have come.
- So the canonical end, Isengard's armies all broken, needs 1, 3, 4, 5, 6, 7, 8, 9, 10 and 11 to fire, 12 not to, and the Entmoot to bring Fangorn into the war by 6 March. Without help at dawn the Hornburg falls; with help but no swallowing, the siege usually runs on to the date cap.

## What 1,000 seeds give with these values

Seeds 1 to 1,000, with no fate placements and ticket 14's values (`lotr-tactics batch tests/LotrTactics.Tests/Fixtures/rohan-and-the-ents/scenarios/rohan-and-the-ents.json`). The last column is how often the anchor fired in the runs where it rolled.

| Anchor | Rolled | Fired | Fired when rolled |
| --- | --- | --- | --- |
| Aragorn, Legolas and Gimli meet Gandalf in Fangorn | 100.0% | 97.5% | 97.5% |
| Éomer is arrested at Gríma's word | 100.0% | 89.2% | 89.2% |
| Saruman's host marches from Isengard | 100.0% | 98.0% | 98.0% |
| Gandalf heals Théoden at Edoras | 97.5% | 92.4% | 94.8% |
| The Ents march on Isengard | 71.5% | 71.2% | 99.6% |
| The second battle of the Fords of Isen | 85.3% | 82.0% | 96.1% |
| Gandalf leaves the king to seek Erkenbrand | 75.6% | 72.8% | 96.3% |
| The Ents break Isengard | 69.6% | 69.0% | 99.1% |
| The Huorns gather at the mouth of the Deeping-coomb | 69.7% | 68.7% | 98.6% |
| Gandalf and Erkenbrand come at dawn | 70.9% | 69.1% | 97.5% |
| The Huorns swallow the broken host | 50.1% | 49.6% | 99.0% |
| The Hornburg is stormed in the night | 98.0% | 2.0% | 2.0% |
| The Entmoot turns away from war | 99.0% | 2.7% | 2.7% |

Isengard's armies are broken in 49.2% of runs (351 of them on 4 March), the Hornburg falls in 27.8%, and time runs out in 23.0%. Seeds 1,001 to 2,000 give 51.1%, 23.3% and 25.6%. Fangorn takes Isengard in 69.5% of runs and ends on the good side in 77.0%; Rohan ends on the good side in 98.0%. With ticket 11's values these were 44.3%, 37.2% and 18.5% (45.4%, 35.1% and 19.5%), with Fangorn good in 98.7% and Rohan in every run; [m3-tuning.md](m3-tuning.md) has how they moved.

Fate's placements move the outcome a long way, over the same seeds:

| Placement | Cost | Broken | Falls | Undecided | Fangorn good |
| --- | --- | --- | --- | --- | --- |
| None | 0 | 49.2% | 27.8% | 23.0% | 77.0% |
| The Ents' march +10 (certain) | 1 | 49.3% | 27.8% | 22.9% | 77.0% |
| The Ents' march −50 | 5 | 27.0% | 27.8% | 45.2% | 77.0% |
| The healing +10 (certain) | 1 | 51.6% | 24.1% | 24.3% | 78.2% |
| The healing −50 | 5 | 23.4% | 65.1% | 11.5% | 70.3% |
| The host's march −50 | 5 | 24.4% | 13.4% | 62.2% | 78.3% |
| The Huorns −50 | 5 | 23.6% | 27.8% | 48.6% | 77.0% |
| Help at dawn −50 | 5 | 25.2% | 63.0% | 11.8% | 75.9% |
| The Entmoot turning away +50 | 5 | 29.6% | 27.8% | 42.6% | 46.7% |
| The Entmoot turning away +98 (certain) | 9.8 | 11.4% | 27.8% | 60.8% | 18.3% |
| The storming +50 | 5 | 22.4% | 64.3% | 13.3% | 71.9% |

Both of the spec's Fate checks hold: lowering the Ents' march by 50 lowers the canonical end by 22 points (at least 15 wanted), and lowering the healing by 50 raises the Hornburg falling by 37 points (at least 10 wanted). `RohanAndTheEntsTargetTests` checks both.

## How ticket 14 tuned them

The milestone's targets, the values tried and the reasons are in [m3-tuning.md](m3-tuning.md). In short:

- The Entmoot is now a real question, decided by Fangorn's disposition rather than by the anchors: Fangorn starts at +42 with a resistance of 9, the felling at the eaves moves it 2 a day and a won argument 15. Neither the felling nor the hobbits settle it alone. Fangorn ends on the good side in about three runs in four.
- The anchors that follow from the Entmoot's verdict (5, 8, 9 and 11) went from 90% or 95% to 99%, and those that bring help at dawn (6, 7 and 10) from 95% to 97%. The canonical end needs ten anchors and the Entmoot together, and at ticket 11's values the chain alone lost nearly half the runs before the Entmoot or the Fords had their say.
- The meeting (1) and the host's march (3) went from 95% to 98%, and the healing (4) from 90% to 95%, so that the Hornburg falls in about one run in four rather than nearly two in five.
- Éomer's arrest (2), the storming (12) and the Entmoot turning away (13) are unchanged.
- At these values Théoden fell in 12.2% of runs over seeds 1 to 1,000 (Éomer then leads Rohan; Rohan's leader was succeeded in 11.7%), Háma in 12.4%, Gamling in 27.8% and Éomer in 5.3%, mostly in sieges that run on to the date cap. Saruman fell to the Ents in 8.3%, Gríma in 3.7% (and was taken in 1.5%), Treebeard in 1.0%, Merry in 0.4% and Pippin in 0.5%.
