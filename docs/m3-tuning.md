# Milestone 3 tuning

How the milestone scenario, `tests/LotrTactics.Tests/Fixtures/rohan-and-the-ents/scenarios/rohan-and-the-ents.json`, was tuned by batch runs (ticket 14), what it gives now, and why each value moved. The anchors themselves are described in [m3-anchors.md](m3-anchors.md), the scenario's cast, armies and starting values in [ticket 10](../.scratch/m3-rohan-and-the-ents/issues/10-rohan-and-the-ents-scenario-cast-armies-and-end-conditions.md) and its anchors' first probabilities in [ticket 11](../.scratch/m3-rohan-and-the-ents/issues/11-rohan-and-the-ents-anchors.md). Milestone 2's tuning, the prior art, is in [m2-tuning.md](m2-tuning.md).

## The targets

The user took them with the recommendations on 1 December 2026 (spec, "Targets"). Over seeds 1 to 1,000, and again over seeds 1,001 to 2,000, with no fate placements:

- Isengard's armies broken, the books' end of the week, in 45–65% of runs, and the most common ending.
- The Hornburg falls in 15–35% of runs.
- Time runs out in at most 30% of runs. The test counts the ending rule's endings with it, as milestone 2's does; no run ends by it.
- Fangorn ends on the good side in 65–85% of runs.
- Rohan ends on the good side in at least 90% of runs.
- Fate visibly moves outcomes: lowering the Ents' march by 50 points lowers the canonical share by at least 15 points, and lowering the healing of Théoden by 50 points raises the Hornburg falling by at least 10 points.

The user also delegated the picks: ticket 11's anchors were the starting point, and every probability that moved is recorded here and in [m3-anchors.md](m3-anchors.md).

`RohanAndTheEntsTargetTests` checks the shares on both seed ranges, and that Fate moves them. `BatchSpeedTests` checks that 1,000 runs finish in under a minute.

## Where it ended up

No fate placements:

| Ending or side | Seeds 1–1,000 | Seeds 1,001–2,000 | Seeds 1–5,000 |
| --- | --- | --- | --- |
| Isengard's armies broken | 49.2% | 51.1% | 49.9% |
| The Hornburg falls | 27.8% | 23.3% | 26.5% |
| Time runs out | 23.0% | 25.6% | 23.5% |
| Fangorn ends on the good side | 77.0% | 77.4% | 77.6% |
| Rohan ends on the good side | 98.0% | 98.1% | 98.3% |

Ticket 11 left them at 44.3% / 37.2% / 18.5% on seeds 1–1,000 and 45.4% / 35.1% / 19.5% on seeds 1,001–2,000, with Fangorn good in 98.7% and 99.0% and Rohan in 100% and 99.8%.

No run ends by the ending rule: no side loses all its characters in eight days. Rohan never ends on the evil side; in the 2% of runs where it isn't good at the end it is neutral (below).

| Anchor (seeds 1–1,000) | Ticket 11 | Now | Rolled | Fired |
| --- | --- | --- | --- | --- |
| Aragorn, Legolas and Gimli meet Gandalf in Fangorn | 95% | 98% | 100.0% | 97.5% |
| Éomer is arrested at Gríma's word | 90% | 90% | 100.0% | 89.2% |
| Saruman's host marches from Isengard | 95% | 98% | 100.0% | 98.0% |
| Gandalf heals Théoden at Edoras | 90% | 95% | 97.5% | 92.4% |
| The Ents march on Isengard | 90% | 99% | 71.5% | 71.2% |
| The second battle of the Fords of Isen | 95% | 97% | 85.3% | 82.0% |
| Gandalf leaves the king to seek Erkenbrand | 95% | 97% | 75.6% | 72.8% |
| The Ents break Isengard | 95% | 99% | 69.6% | 69.0% |
| The Huorns gather at the mouth of the Deeping-coomb | 95% | 99% | 69.7% | 68.7% |
| Gandalf and Erkenbrand come at dawn | 95% | 97% | 70.9% | 69.1% |
| The Huorns swallow the broken host | 95% | 99% | 50.1% | 49.6% |
| The Hornburg is stormed in the night | 2% | 2% | 98.0% | 2.0% |
| The Entmoot turns away from war | 2% | 2% | 99.0% | 2.7% |

1,000 runs take about 2.7 s through the `batch` command in a Release build, and about 2 s in the test suite's speed check, against a limit of a minute.

### Where each ending comes from

Over seeds 1 to 1,000:

- **Isengard's armies are broken** (492 runs) when help comes at dawn, the Entmoot brings Fangorn into the war by 6 March, and the Ents' four anchors fire: on 4 March, the books' date, in 351 runs, and on 5, 6 and 7 March in 55, 56 and 30, where the Entmoot decided later and the siege, held with help, waited for the wood.
- **The Hornburg falls** (278 runs) where no help comes at dawn: the king was never healed, Erkenbrand fell at the Fords or fell back from them with his riders so that no one was cut off in the Westfold to be found, one of the help chain's anchors missed, or the keep was stormed. It fell on 4 March in 74 runs, 63 of them where the king was never healed, and on 6 or 7 March in 192, all of them runs where he was and his éoreds held the keep a while longer.
- **Time runs out** (230 runs) mostly where help came at dawn (199 runs) but no wood swallowed the host. In 146 runs the Entmoot never brought Fangorn into the war, in 40 it did only on 7 March, too late for the Ents, and in 16 one of the Ents' four anchors missed. In 20 more the host never marched, and in 8 Fangorn came in but no help did, and the Hornburg held to the date cap all the same.

So most undecided weeks are the Entmoot's doing, which is what the spec asked of it, and the Hornburg's fate turns on the healing and the Fords, as in Helm's Deep.

## The Entmoot

The spec asks for the Entmoot to be a real question: Fangorn's starting disposition, its resistance, the hobbits' persuasion, the envoy shift and the tree-fellers' harm together bring the Ents in around 1 or 2 March in most runs but not all, and neither source of sway settles it alone. At ticket 11's values both did. Fangorn started at +40 with a resistance of 6 and the felling moved it 5 a day, so the felling alone brought it to +60 on 3 March in every run, and the hobbits alone, winning about 0.65 contests a day at 5 points each, would have brought it in within the week in about four runs in five. Fangorn ended on the good side in 98.7% of runs, and only Fate's levers on the anchors could keep the Ents at home.

Now:

- **Fangorn starts at +42**, neutral, with a **resistance of 9**. Against it Merry (persuasion 5) wins about one day in eight (11.9%), Pippin (4) about one in thirteen (7.6%), and at least one of them about one day in five (18.6%).
- **A won argument moves it 15** (`sway.envoyShift`), and **the felling at the western eaves 2 a day** (`sway.harmShift`).
- On the moot's first day one won argument isn't enough (42 + 2 + 15 = 59). From 1 March, with two days' felling behind it, one is (61). Both hobbits winning on 30 February brings Fangorn in that day, which happens in about one run in a hundred.
- **The felling alone** takes Fangorn to +58 by 7 March and never brings it in.
- **The hobbits alone** need two won arguments. With the fellers taken out and no anchors, Fangorn ended on the good side in 45.2% of runs over seeds 1 to 1,000 and 47.9% over seeds 1,001 to 2,000.
- **Together**, with no anchors, it ended good in 81.2% and 80.8%. With the anchors, 77.0% and 77.4%: the Entmoot turning away keeps it out in a few runs, and the runs where the Hornburg falls early end before a late moot decides.
- **How the sway splits.** At the moment Fangorn came into the war (seeds 1 to 1,000, with anchors, leaving out the runs where the Entmoot turned away), the felling had moved it 7.4 points on average and the hobbits 16.5. In 690 of those 766 runs a single won argument did it, which without the felling would have needed a second; in 74 it took two, and in 2 three. So the hobbits supply about two-thirds of the sway, but the felling is what lets one argument carry the moot.
- **When.** Over seeds 1 to 1,000, Fangorn came into the war by 1 March in 31.4% of runs, by 2 March in 43.3%, by 3 March in 52.5%, by 4 March in 61.4%, by 5 March in 68.6%, by 6 March in 72.5%, and by the end of the week in 77.0%. The Ents march the morning after, from 2 March, so they march on the books' day in about a third of runs.

### Why it decides later than the spec hoped

The spec's further note hoped for the Ents to come in "around 1 or 2 March in most runs, but not all". With these mechanics that can't be had together with its target of Fangorn ending good in 65–85% of runs, and the targets won:

- Nothing in this slice argues against the Ents. The felling and the hobbits only ever push Fangorn towards the good side, and Treebeard, neutral while Fangorn is, pulls nowhere. So the sway only adds up over the week.
- For one run in five to end with the Ents still at home, the hobbits must fail every day for eight days. The surest way to that is a single big, rare step, one won argument, which comes with the same chance each day. With a daily chance of about one in five, a third of runs decide by 1 March, under half by 2 March, and the rest spread through the week.
- Any arrangement that brings most runs in by 2 March makes a week-long failure rarer still: the two-argument designs tried, which brought Fangorn in by 2 March in at most four runs in ten, already left it good at the end in 85–91% of runs (below).

So the Entmoot decides on 1 or 2 March in a plurality of runs, not most. Getting both would need something that argues against the Ents, such as an envoy of Saruman's at the moot or harm to Fangorn by the good side, or a hazard that falls as the moot drags on. Neither is in this milestone's scope; the gap is recorded below.

### What the envoy shift does to Rohan

The envoy shift belongs to the scenario, not to a faction, so Gríma's won arguments at Edoras now move Rohan 15 points too, against Háma's persuasion of 4 (Gríma wins about four days in five) or Gandalf's 10.

- **With the anchors**, Rohan ends on the good side in 98.0% and 98.1% of runs. Gandalf reaches Edoras on 2 March in 97.5% of runs and heals the king in 94.8% of those; once healed, Gríma flees and Théoden pulls Rohan back. Where the healing misses, Gandalf stays and argues, and wins about four times as often as Gríma. Rohan ends neutral in 2% of runs, every one of them a run where the three hunters never met Gandalf, so he never came to Edoras.
- **Without the anchors**, Gríma's counsel takes Rohan out of the war in nearly every run: it ended good in 0.9% of runs over seeds 1 to 1,000, against 66.5% with ticket 10's values. That is the spec's danger, a king held by a traitor's counsel keeping his people out of the war, and in the slice only the meeting and the healing stand between Rohan and it.
- **The leader's pull stays at 2.** Ticket 10 set it so that the dominated king and Gríma together wouldn't take Rohan out of the war in most runs without Gandalf. At an envoy shift of 15 Gríma does that by himself, and the pull hardly shows within the week: without anchors Rohan ended good in 2.9% at a pull of 0, 0.9% at 2 and 0.0% at 5, and with them in 98.0% at 2 and 97.6% at 5. There was no reason to move it.

## What changed, and why

### The sway values (scenario data)

| Value | Ticket 10 | Now | Why |
| --- | --- | --- | --- |
| Fangorn's starting disposition | +40 | +42 | So that from 1 March one won argument, with the felling, brings the Ents in, while the felling alone stops at +58. |
| Fangorn's resistance | 6 | 9 | The Ents are slow to be roused; at 9 the hobbits win a day's argument about one day in five, so in about one run in five they never win one all week. |
| `sway.envoyShift` | 5 | 15 | One won argument has to count for most of the gap to +60. At 5 each argument was small and the moot came in steadily, never failing; at 10 a two-argument moot came in too often (below). |
| `sway.harmShift` | 5 | 2 | At 5 the felling alone brought Fangorn in on 3 March in every run. At 2 it never does within the week, but it closes the last points that one argument leaves. It also binds Rohan less to the good side when the host harms its lands, which the anchors make up for. |
| `sway.leaderPull` | 2 | 2 | Above. |

### The anchors' probabilities

The canonical end needs ten anchors to fire, the storming not to, the Entmoot to decide by 6 March and the Fords' battle to leave Erkenbrand cut off. At ticket 11's probabilities the ten anchors alone lost nearly half the runs, before the Entmoot or the war had any say, so once the Entmoot was a real question the canonical end fell to about 34% of runs. As in milestone 2, the uncertainty is meant to live where the war, or here the moot, decides it; the anchors that follow from those decisions are as good as certain.

- **The Ents' march, their breaking of Isengard, the Huorns gathering and the Huorns swallowing the host: 99%** (from 90% for the march and 95% for the rest). Each follows from the Entmoot's verdict. In Helm's Deep the Huorns' 95% stood in for the Entmoot, which that slice doesn't play; here it is played. At 98%, with the help chain at 98% too, the week was left undecided in 29.1% of runs on seeds 1,001–2,000, a point under the ceiling.
- **The Fords, Gandalf seeking Erkenbrand and help at dawn: 97%** (from 95%). They bring help at dawn, and so decide whether the Hornburg falls. The Fords' battle already leaves Erkenbrand there to be cut off in only about seven runs in eight.
- **The meeting and the host's march: 98%** (from 95%). A meeting that misses keeps Gandalf in the eaves, so no healing and no help; a host that stays home makes a quiet week that always runs out of time.
- **The healing: 95%** (from 90%). Once Gandalf stands before the king the books leave no doubt. It is still the lever Fate pulls for the Hornburg.
- **Éomer's arrest (90%), the storming (2%) and the Entmoot turning away (2%)** are unchanged. The last two have no canonical basis, and design §3 starts such anchors near zero for Fate to raise, so the Entmoot's doubt was not put there.

### The armies

The Ents (3,000 at morale 100) and the tree-fellers (500 at morale 60) are unchanged. Neither strength moves an ending: the Ents meet only the garrison, whatever is left of which the breaking anchor removes, and pass the fellers without a fight (below).

## What was tried and left alone

Each was measured on both seed ranges. "Broken / falls / time" are the endings' shares; "Fangorn" is how often it ended on the good side.

| Tried | Broken / falls / time (1–1,000) | Broken / falls / time (1,001–2,000) | Fangorn | Why it was left |
| --- | --- | --- | --- | --- |
| Ticket 11's values, as they stood | 44.3 / 37.2 / 18.5 | 45.4 / 35.1 / 19.5 | 98.7 / 99.0 | Fangorn nearly always good, the Hornburg falling too often. |
| A two-argument moot: start +35, harm 2, shift 10, resistance 7, ticket 11's anchors | 37.1 / 37.1 / 25.8 | 38.8 / 35.1 / 26.1 | 90.1 / 91.1 | Fangorn over 85%. By 2 March in 41%, but on 7 March the felling makes one argument enough, and half the runs still undecided then come in on that last day. |
| The same with resistance 8 | 27.5 / 37.1 / 35.4 | 28.7 / 35.1 / 36.2 | 78.8 / 79.7 | Fangorn in range, but in only 23% by 2 March, and far too few canonical ends. |
| Start +40, harm 1, shift 10, resistance 7, ticket 11's anchors | 37.1 / 37.1 / 25.8 | 38.7 / 35.1 / 26.2 | 84.7 / 85.0 | The felling makes no difference: two arguments are needed with or without it. |
| Start +38, harm 1, shift 10, resistance 7, with the meeting, host, Fords, Gandalf seeking Erkenbrand and dawn at 98%, the healing and the Ents' march at 95% | 49.0 / 26.5 / 24.5 | 51.1 / 22.1 / 26.8 | 85.8 / 87.1 | Fangorn over 85%. |
| The final moot with Pippin's persuasion 5, all canonical anchors at 98% (the healing 95%) | 53.1 / 25.4 / 21.5 | 54.9 / 20.9 / 24.2 | 84.0 / 83.4 | Fangorn a point under its ceiling, and it changes a rating Pippin has had since milestone 1. |
| The final moot, all canonical anchors at 98% (the healing 95%) | 48.7 / 25.4 / 25.9 | 50.0 / 20.9 / 29.1 | 77.1 / 77.7 | Time a point under its ceiling on the second range. |
| The final moot, the Ents' four anchors at 99% and the help chain at 98% | 50.8 / 25.4 / 23.8 | 52.4 / 20.9 / 26.7 | 77.1 / 77.7 | Within the targets; the help chain at 97% centres the Hornburg's falls better (27.8 and 23.3). |
| The final values, but the help chain at Helm's Deep's 95% | 46.3 / 32.1 / 21.6 | 48.3 / 27.8 / 23.9 | 76.8 / 77.2 | The canonical end a point from its floor. |
| The same, with help at dawn alone at 98% | 47.4 / 30.5 / 22.1 | 49.9 / 25.0 / 25.1 | 77.0 / 77.4 | Two points from the floor. |
| The final values, the meeting at 95% and the help chain at 98% | 50.2 / 26.2 / 23.6 | 50.7 / 21.7 / 27.6 | 76.7 / 77.5 | Rohan good in only 95–96%, and time nearer its ceiling. |
| The final values, the Ents 1,000, 2,000 or 5,000 strong | 49.2–49.4 / 27.8 / 22.8–23.0 | 51.0–51.1 / 23.3 / 25.6–25.7 | 77.0 / 77.4 | No effect on the endings. At 5,000 the garrison breaks in battle before the anchor rolls in a third of runs; nothing else changes. |
| The final values, the fellers 200 or 1,500 strong | 49.2 / 27.8 / 23.0 | 51.0 / 23.3 / 25.7 | 77.0 / 77.4 | No effect: they stand at the eaves and the Ents pass them. |
| The final values, the leader's pull 1 or 5 | 49.2 / 27.8 / 23.0 and 49.2 / 26.7 / 24.1 | 51.1 / 23.3 / 25.6 and 51.1 / 22.3 / 26.6 | 77.0–77.5 | Rohan good in 98.0% at 1 and 2, 97.6% at 5; no reason to move it. |

So the Entmoot's values decide how often Fangorn comes in, the anchors after it decide how much of that reaches the canonical end, and the help chain decides the Hornburg. The armies' strengths decide none of them.

## Fate moves the outcome

With the scenario's own budget of 12 points, over seeds 1–1,000:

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

`RohanAndTheEntsTargetTests` checks that lowering the Ents' march by 50 lowers the canonical share by at least 15 points (it lowers it by 22), and that lowering the healing by 50 raises the Hornburg falling by at least 10 points (it raises it by 37). With the anchors after the Entmoot at 99%, raising them is worth little; the levers that matter are lowering them, the healing, help at dawn, and the Entmoot turning away, which can now keep the Ents at home in most runs.

## Losses

Over seeds 1 to 1,000, the share of runs in which each character was killed:

| Killed | Ticket 11 | Now |
| --- | --- | --- |
| Théoden | 8.7% | 12.2% |
| Háma | 9.3% | 12.4% |
| Gamling | 22.9% | 27.8% |
| Erkenbrand | 8.0% | 9.3% |
| Éomer | 4.5% | 5.3% |
| Gimli | 3.6% | 5.0% |
| Legolas | 3.0% | 4.6% |
| Aragorn | 1.9% | 3.3% |
| Gandalf | 0.4% | 0.6% |
| Saruman | 12.4% | 8.3% |
| Gríma | 3.3% | 3.7% |
| Treebeard | 1.4% | 1.0% |
| Merry | 2.0% | 0.4% |
| Pippin | 1.7% | 0.5% |

More of the king's company die because more of them ride to the Hornburg (the healing fires in 92.4% of runs, from 85.4%) and more sieges run on to the date cap with help but no wood, where the battle rules put the defenders' characters at risk each day, as in milestone 2. Rohan's leader was succeeded, by Éomer, in 11.7% of runs. Fewer fall at Isengard because the Ents come there less often. Théoden ended the week still under Gríma's hold in 7.6% of runs.

## The other exit checks

- **Golden runs.** Both of the scenario's were regenerated from the CLI, in `rohan-and-the-ents.seed-1.txt` and `rohan-and-the-ents.seed-1.placements.txt`:
  - At seed 1 the healing still misses, at 95%. The Entmoot comes in only on 4 March, the day the Hornburg falls, so the Ents never march.
  - In the run with placements the Entmoot also comes in on 4 March. The Ents march and break Isengard on 5 March, and the Huorns, lowered to 49%, roll that day and miss, so the siege runs on to the date cap as before. The last placement, +10 on the Ents' march, moved from tick 4 to tick 6, so that it still comes after its anchor has rolled and costs nothing: at tick 4 it would now come before the roll, on 5 March. `golden-runs.json` has the new tick; its other entries are unchanged.
  - `npm run golden` in `web/` plays all six golden runs through the WebAssembly core, and they match.
- **The viewer's smoke check** still plays seed 1 with the healing raised by 20, and passes. Fangorn's starting value in its day-0 faction panel and its first day is now +42. It joins the good side on day 5 (after 4 March), and Théoden is free from day 3.
- **Speed**: `BatchSpeedTests.AThousandRunsOfRohanAndTheEntsFinishInUnderAMinute`, about 2 s.
- **Milestones 1 and 2**: their scenarios, maps, golden runs, target shares and speed checks are unchanged.
- **Tests that followed the old values**:
  - The cast test pins the new start, resistance and sway values.
  - The without-anchors tests now check the real question (the felling alone never brings Fangorn in, the hobbits alone do far less often than both together) and Gríma taking Rohan out of the war without Gandalf.
  - Per-anchor tests that assumed the Ents had always marched by 4 March now count only the runs where the Entmoot decided in time: the Ents' march, the breaking of Isengard, help at dawn and the swallowing.
  - The Entmoot turning away: where it fires, the Ents now seldom march, and hardly ever before 6 March.

## Gaps that remain

- **The Entmoot decides on 1 or 2 March in under half the runs**, not most (above). Something that argues against the Ents would let it decide early in most runs and still fail in some.
- **One envoy shift for every faction.** Raising it for the Entmoot made Gríma three times as persuasive at Edoras, so without Gandalf Rohan leaves the war in nearly every run, and the target of Rohan good in 90% or more holds because the meeting and the healing are near-certain. An envoy shift per faction, or per envoy, would let the two be tuned apart. The full default scenario will need to decide.
- **The host is never broken by battle**, as in milestone 2: with help but no Huorns the siege always runs on to the date cap, which is where most undecided weeks and most of Rohan's losses come from.
