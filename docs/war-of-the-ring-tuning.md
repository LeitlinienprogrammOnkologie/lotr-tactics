# The War of the Ring's tuning

How the Road's arc of the War of the Ring, `data/scenarios/war-of-the-ring/`, was tuned by batch runs (ticket 29), and what the rest of the war does untuned: how it's decided while the arcs between Rivendell and Mount Doom are missing, and where its runs wander or stall. Only the Road is tuned (P12). The anchors are described in [the anchors' review](war-of-the-ring/anchors.md), which has the tuned chances. The Road slice's own tuning, the prior art, is in [m1-tuning.md](m1-tuning.md).

## The targets

The spec ("Verdicts and tuning") keeps the spirit of milestone 1's. On seeds 1 to 1,000, and again on seeds 1,001 to 2,000:

- Without Fate, Frodo reaches Rivendell in 60–75% of runs.
- 3 points spent well move that by 10 to 20 percentage points, for and against (ADR-0010).

"Reaches Rivendell" is the event itself: Frodo is at Rivendell, in a company there, and holds the Ring. The arc was tuned by `the-nine-go-home` firing, which needs only that Frodo is at Rivendell and no one on the Shadow's side holds the Ring, so it also fires when Sam, Merry, Pippin or Aragorn has the Ring and Frodo hasn't. The whole-branch review of milestone 5 found that the two differ on 7 to 20 of each thousand seeds, always that way, and moved the test to the event. The targets still hold. A run counts as settled once Frodo is there with the Ring, once the war has its verdict, or on 25 December 3018, when the Fellowship set out in Appendix B. In 2,000 runs no one arrives later than 17 November, so the date only stops the runs that will never arrive.

`WarOfTheRingRoadTests` checks both with `FateReach`. The points it spends are the best plans found below: for Frodo, three against `weathertop`, and against him, three against `gildors-elves`, all placed on the first day.

## Where it ended up

| | Seeds 1–1,000 | Seeds 1,001–2,000 |
| --- | --- | --- |
| Frodo reaches Rivendell with the Ring, without Fate | 64.3% | 63.6% |
| With three points against `weathertop` (for him) | +14.2 | +14.5 |
| With three points against `gildors-elves` (against him) | −17.3 | −17.8 |

Counted by `the-nine-go-home`, as when the arc was tuned, they were 65.3% and 65.3%, +13.9 and +13.6, and −17.0 and −17.5. The tables below, and the anchors' review, were measured by the anchor, which counts a point or two more arrivals than the event and moves by much the same.

Ticket 27 left it at 62.6% and 62.9%. Then three points for Frodo moved it at most 12.3 points, but three against him moved it 24 to 26 (against `strider-joins-at-bree`) and 20 to 21 (against `gildors-elves`), more than ADR-0010 asks.

## What changed, and why

Three chances in `anchors/the-road-to-rivendell.json`. The [anchors' review](war-of-the-ring/anchors.md#arc-the-road-to-rivendell) says so and has the new ones, which its tests read.

| Anchor | Reviewed | Now |
| --- | --- | --- |
| `gildors-elves` | 75% | 85% |
| `strider-joins-at-bree` | 85% | 95% |
| `glorfindel-clears-the-bridge` | 95% | 75% |

- **Three against a likely hinge do much more than three for it.** One point doubles or halves the odds. At 85% three for give 98%, 13 points more, and three against give 41%, 44 points less. Frodo's chances hung on two such hinges. Without Strider only about 15% arrived, since the raid on the inn is then certain and the Riders catch the hobbits on the Road east of Bree. Without Gildor's word no one clears the Bridge or brings the flood, and about 30% arrived.
- **Strider at 95%** leaves three against him at 70%, 25 points less, so they now move the arrival by about 12.
- **Gildor at 85%** takes back most of what Strider's change and the Bridge's change below do to the arrival, and three against him are now the strongest plan against Frodo, at about 17.
- **Glorfindel clears the Bridge 75% of the time, not 95%.** The best plan for Frodo is to keep him from being attacked at Weathertop, since the Bridge's two anchors and the Witch-king's hunt follow only from that attack. Making the attack costlier makes that plan worth more: when the Bridge is held, the five hunt from it and 17% of those runs arrive, while 95% arrive when Weathertop isn't attacked. It also brings the arrival back down to 65%.

Each of the three is a chance only. No effect or precondition changed, and the review's sentences stand.

## What was tried

On seeds 1 to 1,000 and 1,001 to 2,000, through a tool outside the repository that played the war with the Road's file swapped and every 3-point plan over the four hinges that matter. "Best for" and "best against" are the best of those plans.

| Trial | Without Fate | Best for | Best against | Why not |
| --- | --- | --- | --- | --- |
| Ticket 27's values | 62.6 / 62.9 | +12.3 | −24.3 / −26.1 (Strider), −20.5 / −21.2 (Gildor) | Too much against |
| The raid places no Riders at Bree | 68.3 / 70.3 | | −27 (Strider) | Still too much against, and it changes an effect the review accepted |
| Strider 90% | 65.9 / 65.6 | | −22 | Still too much against |
| Strider 90%, Gildor 80% | | +10.3 | −21.3 | Too much against, and barely enough for |
| Only the Witch-king hunts from the held Bridge | | about +10 | −27 (Strider) | Changes an effect, and doesn't help against |
| Strider 93%, the Bridge cleared 80% | 60.9 / 62.5 | +15 | −19 | Too near the lower edge without Fate |
| Strider 95%, the Bridge cleared 80%, Gildor 80% | 64.2 / 65.5 | +14.9 / +13.3 | −18.0 / −19.7 | Against is close to its edge |
| Strider 95%, the Bridge cleared 80%, Gildor 85% | 66.7 / 67.6 | +13.0 / +11.9 | −17.4 / −18.5 | Would do, but for is close to its edge on the second range |
| **Strider 95%, the Bridge cleared 75%, Gildor 85%** | **65.3 / 65.3** | **+13.9 / +13.6** | **−17.0 / −17.5** | Taken |

## Fate on the Road

The Road's hinges roll between 24 September and 20 October, within 30 days of the start, so the early bonus of one and a half never counts there. `tom-bombadil` and `the-nine-at-the-ford` hardly move the arrival: three points either way on either change it by half a point at most. The other four do. Every way to spend three points on them, each in the direction that helps Frodo or harms him, in points of arrival on seeds 1 to 1,000 and 1,001 to 2,000:

| For Frodo | 1–1,000 | 1,001–2,000 | | Against Frodo | 1–1,000 | 1,001–2,000 |
| --- | --- | --- | --- | --- | --- | --- |
| `weathertop` −3 | +13.9 | +13.6 | | `gildors-elves` −3 | −17.0 | −17.5 |
| `decoy-beds` +1, `weathertop` −2 | +12.5 | +13.1 | | `gildors-elves` −2, `weathertop` +1 | −14.0 | −15.5 |
| `strider-joins-at-bree` +1, `weathertop` −2 | +11.8 | +11.8 | | `gildors-elves` −2, `decoy-beds` −1 | −12.7 | −13.1 |
| `gildors-elves` +1, `weathertop` −2 | +10.7 | +11.7 | | `gildors-elves` −2, `strider-joins-at-bree` −1 | −12.4 | −13.0 |
| `gildors-elves` +1, `decoy-beds` +1, `weathertop` −1 | +9.4 | +9.7 | | `strider-joins-at-bree` −3 | −11.8 | −12.2 |
| `decoy-beds` +2, `weathertop` −1 | +9.6 | +9.2 | | `gildors-elves` −1, `decoy-beds` −1, `weathertop` +1 | −10.0 | −10.8 |
| `strider-joins-at-bree` +1, `decoy-beds` +1, `weathertop` −1 | +9.8 | +8.2 | | `gildors-elves` −1, `strider-joins-at-bree` −2 | −10.4 | −10.3 |
| `gildors-elves` +1, `strider-joins-at-bree` +1, `weathertop` −1 | +8.8 | +8.4 | | `gildors-elves` −1, `decoy-beds` −2 | −10.7 | −9.8 |
| `gildors-elves` +2, `weathertop` −1 | +7.7 | +8.6 | | `gildors-elves` −1, `strider-joins-at-bree` −1, `weathertop` +1 | −9.2 | −10.6 |
| `gildors-elves` +1, `decoy-beds` +2 | +7.2 | +7.5 | | `gildors-elves` −1, `weathertop` +2 | −9.4 | −10.3 |
| `gildors-elves` +1, `strider-joins-at-bree` +1, `decoy-beds` +1 | +7.4 | +6.8 | | `gildors-elves` −1, `strider-joins-at-bree` −1, `decoy-beds` −1 | −9.5 | −9.2 |
| `gildors-elves` +2, `decoy-beds` +1 | +6.9 | +7.3 | | `strider-joins-at-bree` −2, `decoy-beds` −1 | −9.2 | −9.2 |
| `strider-joins-at-bree` +2, `weathertop` −1 | +7.3 | +6.3 | | `strider-joins-at-bree` −2, `weathertop` +1 | −8.3 | −9.7 |
| `gildors-elves` +2, `strider-joins-at-bree` +1 | +6.2 | +6.2 | | `decoy-beds` −2, `weathertop` +1 | −8.6 | −9.1 |
| `strider-joins-at-bree` +1, `decoy-beds` +2 | +6.9 | +5.3 | | `strider-joins-at-bree` −1, `decoy-beds` −2 | −8.9 | −8.6 |
| `decoy-beds` +3 | +5.8 | +5.1 | | `decoy-beds` −3 | −9.0 | −8.3 |
| `gildors-elves` +3 | +5.0 | +5.8 | | `strider-joins-at-bree` −1, `decoy-beds` −1, `weathertop` +1 | −7.5 | −8.5 |
| `gildors-elves` +1, `strider-joins-at-bree` +2 | +4.7 | +4.9 | | `decoy-beds` −1, `weathertop` +2 | −6.7 | −7.9 |
| `strider-joins-at-bree` +2, `decoy-beds` +1 | +4.9 | +3.9 | | `strider-joins-at-bree` −1, `weathertop` +2 | −5.6 | −7.7 |
| `strider-joins-at-bree` +3 | +2.6 | +2.1 | | `weathertop` +3 | −4.7 | −5.9 |

For Frodo, the points do most on `weathertop`, the one hinge at 75% whose helpful direction is down, where a point does most. Against him they do most on the likeliest hinge whose miss costs most, `gildors-elves`. A player who spreads them does less either way.

## How the Road is won and lost

Of the 2,000 runs, how often Frodo arrived where each anchor fired and where it missed. The anchors that only follow another have no misses.

| Anchor | Fired | Arrived | Missed | Arrived |
| --- | --- | --- | --- | --- |
| `gildors-elves` | 1,681 | 71.6% | 319 | 32.3% |
| `black-riders-in-the-shire` | 1,946 | 64.3% | 54 | 100% |
| `tom-bombadil` | 1,687 | 64.1% | 259 | 66.0% |
| `strider-joins-at-bree` | 1,896 | 68.1% | 104 | 14.4% |
| `decoy-beds` | 1,371 | 74.2% | 473 | 46.9% |
| `raid-on-the-inn` | 575 | 40.9% | | |
| `weathertop` | 1,327 | 65.0% | 453 | 95.1% |
| `glorfindel-clears-the-bridge` | 816 | 95.6% | 281 | 18.1% |
| `the-bridge-is-held` | 479 | 17.3% | | |
| `glorfindels-ride` | 1,409 | 81.1% | 67 | 88.1% |
| `ford-of-bruinen` | 741 | 99.9% | 40 | 100% |
| `the-nine-at-the-ford` | 2 | 100% | 114 | 100% |

The Ring was taken in 694 runs: in 170 between 28 September and 2 October, at Bree or on the way out of it, in 42 at Weathertop, in 364 from 8 to 12 October, on the way to the Last Bridge or at it, in 114 from 13 to 17 October and in 4 at the Ford. The Witch-king took it in 387, the second Rider, one of the raid's two, in 215, Khamûl in 83 and the fourth Rider in 9. In 89 of them Strider never joined.

## How the war is decided without the missing arcs

The arcs between Rivendell and Mount Doom aren't written: the Council, Moria, Lórien, the Breaking and those after. So no anchor can destroy the Ring, and the Free Peoples' verdict can't come yet ([Left out on purpose](war-of-the-ring/anchors.md#left-out-on-purpose)). The war ends with the Ring back with Sauron in 990 runs of seeds 1 to 1,000 and 986 of seeds 1,001 to 2,000. That's expected until the arcs are written, and it isn't tuned. There are three ways it goes.

- **The Nine take the Ring on the Road** (about 35% of runs). Whoever took it rides for Barad-dûr, and the verdict comes between 19 November and 13 December 3018. On seeds 1 to 1,000 it was the Witch-king in 194 runs, the second Rider in 108, Khamûl in 29 and the others in 16. On seeds 1,001 to 2,000 it was 188, 97, 46 and 16.
- **Frodo reaches Rivendell and waits there** (about 64%). Nothing leads the Fellowship on, so he sits in Rivendell while the Ring drains 0.3 will a day. His will runs out around 1 June 3019, he claims the Ring, and `frodo-turned` sends him to Barad-dûr by the High Pass and Dol Guldur. The verdict comes between 22 June and 9 August 3019, half of them by 6 July, in 643 and 639 runs. One run of the second range took more than two years.
- **Someone else claims the Ring, and no one sends them to Mordor** (10 and 14 runs). A companion at Rivendell who held the Ring when their will ran out, or a Rider who took it after the Nine had turned home, keeps it. Of the 24 holders, 15 were Aragorn, and the others Bilbo, Elladan, Pippin, Sam, Erkenbrand and, in seed 364, the Witch-king at Minas Morgul. Only `frodo-turned` and the ten anchors of the Ring at Barad-dûr move the Ring towards Sauron, and they ask for Frodo or a Rider who is hunting. These runs end undecided after a year in which no one is taken, slain or turned, between 630 and 1,946 days after the start.

Played on after the verdict, as the command line and the golden run play it, the Ring back with its maker takes a point of hope a day from everyone on the Free Peoples' side. They give up one by one, and the war ends with no one left to stand against the Shadow: about 13 January 3020 where Frodo brought the Ring, and between late May and late June 3019 where the Nine did.

Meanwhile the war in Rohan plays as the review proposed (question 9), and no one comes to it. Saruman calls the Dunlendings, Théodred falls at the Fords on 25 February, the host marches on 1 March, breaks Erkenbrand's riders and the Fords' guards and takes the Hornburg about 5 March. Gandalf, the king's healing and the hunters wait for the arc of the Breaking. On seeds 1 to 1,000, stopped at the verdict, the Hornburg fell in 637 of the 653 runs where Frodo arrived. Where the Nine took the Ring, the verdict came before February, so a batch never sees Rohan's war in those runs. The eleven anchors that wait for the Breaking's arc never roll: the hunters' meeting with Gandalf, Éomer's arrest, the healing, the search for Erkenbrand, the dawn, the felling, the Entmoot, the Ents' march and their breaking of Isengard, and the Huorns' two.

No faction changes side in any run. The Dúnedain's leader is succeeded in 9.4% and 9.7% of the two ranges, against 6.8% at ticket 27's values, probably because Aragorn is on the Road with Frodo more often now.

## Where runs wander or stall

Over seeds 1 to 1,000 and 1,001 to 2,000, played to the war's ending:

- **Most days are quiet.** In half the runs at least 81% of the days have no entry in the chronicle. A run's chronicle has about 420 entries.
- **The moves come in bursts.** Counted as the chronicle's departures and arrivals of companies and armies, over 1,000 runs, by 30 days from the start. In the first 30 days there are about 130,000: the hobbits, the Riders, and the cast making for Rivendell, Bree and the Gap of Rohan. In the next 60 days, 56,000 and 27,000: mostly the Nine riding back to Minas Morgul the long way round, by the Gap of Rohan and the Westfold. Then nothing from late December to late February. Then 34,000 in late February and March, Saruman's host and the riders of Rohan. Then nothing until late May. Then 14,000 from late May to mid August, Frodo's walk to Barad-dûr. After that there's nothing in any run.
- **The longest quiet stretch** is 89 days in half the runs. It starts in late February or March 3019 in 571 and 550 runs: after the Hornburg falls, until Frodo turns or until the ending. Or it starts in late September or October 3019 in 401 and 420 runs: once the last of the Free Peoples have given up, until the ending comes, three months later.
- **Rivendell is where the war stalls.** From late October 3018 until June 3019 the Fellowship, Gandalf, Boromir, Legolas and Gimli sit in Rivendell. Nothing leads them on until the Council's arc is written.
- **The armies sit at home.** Only Rohan's front moves. No army but Rohan's is broken in any run, and from March to May nothing moves at all.
- **The Black Riders wander in the Shire** for weeks after the hobbits have left it, in seed 1 and in many others, hunting a trail that is gone.
- **The Ring passes among the hobbits.** In 4 runs of 2,000 it passes from one hobbit to another three times or more. In seed 300 Pippin wins it back from a Rider on 4 October and carries it until his will runs out on 25 May 3019. Then it passes 8 times in 78 days between him and the other three hobbits. In seed 1338 it passes 6 times in 343 days.

## What the chronicle shows, and why

Ticket 27 asked for two things to be looked at: names that start with "The" written with a capital in the middle of a sentence, and hobbits passing the Ring among themselves for months. Neither has a fix in the data or the templates alone, so both are reported here with their cause in the rules, as are the others seen in the same runs.

- **"The" in the middle of a sentence**, as in "Word comes from Aragorn of The Witch-king's riders", "The will of The Witch-king is spent" or "but The fifth Black Rider can play no part in it". A name goes into a template as written, and the same templates put names both first in a sentence and after other words. The engine doesn't capitalise an entry's first letter, so neither "The Witch-king" nor "the Witch-king" is right everywhere. Lowercasing the names in the data would put a small letter at the start of every sentence that begins with one. Rewriting the templates so that no name begins a sentence would mean rewriting most of them, the engine's and the scenarios'. The cause is a rule: once the engine capitalises an entry's first letter, the data can write "the Witch-king". Places have the same trouble the other way round: "making for Fords of Isen" lacks an article, since "the Fords of Isen" would start sentences with a small letter.
- **The Ring passing among the hobbits.** A holder whose will is spent claims the Ring and turns to the Shadow. His companions then set upon him day after day, take the Ring and win it, until one of them claims it in turn, or he takes it back and claims it again. Only `frodo-turned` sends a claimer to Barad-dûr, so the Ring stays among them. The cause is the content of the arc "The Ring taken": it needs an anchor for a claimer who isn't Frodo, or one that takes the Ring from Rivendell. That's a new anchor for review, not a fix.
- **A company keeps its name when its leader leaves**, as in "Word comes from Frodo and his companions of Frodo" or "Frodo set upon Frodo and his companions" after Frodo has turned. The company's name is fixed in the data, and the rules don't rename it when it splits.
- **A Rider who takes the Ring after the Nine have turned home stays at Minas Morgul** (seed 364). The goals `the-nine-go-home` gives have no second goal to reach Barad-dûr, which every hunt has. Adding it would change a reviewed effect of the rest of the war, so it's left for the arc that comes after the Road.
- **The Shadow's own are "corrupted" to the Shadow.** The Witch-king, at will 0 with the Ring, "turns against old friends". The rule turns any claimer to the Ring's side, and the template doesn't know he's already on it.
- **Free hobbits fall upon the Riders day after day**, probably drawn by the Ring, as ticket 23 saw.

## Speed

`WarOfTheRingSpeedTests` times 1,000 runs of the war, each played to its verdict as `batch` plays them, against the reference batch, the road to Rivendell's 1,000 runs, timed in turns beside them. The limit is 50 times, the generated world's. They take 18 to 20 times as long: a run to its verdict takes 7.5 to 8.8 ms of CPU time, and the reference batch 0.41 to 0.44 s. The generated world's check, at 41 to 42 times, stays beside it.

A run to its verdict isn't the generated world's half-year run: about a third are decided in November or December 3018, and the rest go on to about July 3019. So a report beside the check, `HalfYearRunsOfTheWarAsAMultipleOfTheReferenceBatch`, times 1,000 runs of the war each played for half a year, the generated world's 182 days, in the same way against the same reference batch. A run whose war has its verdict sooner plays on to the half year, and none of the runs timed ended before it. They take 15.7 to 16.7 times as long: 7.2 to 8.5 ms a run, with the reference batch at 0.45 to 0.52 s (milestone 5's whole-branch review, three times on one machine). It's found only with `LOTR_TACTICS_REPORT=1`, as the cost report is.

## The golden run

`tests/LotrTactics.Tests/GoldenRuns/war-of-the-ring.seed-1.txt` pins seed 1, played to the war's ending as `lotr-tactics run data/scenarios/war-of-the-ring/scenario.json --seed 1` prints it. golden-runs.json lists it, so the browser's check plays it too. Its chronicle is the same before and after the tuning. It has 413 lines, and the command line's reports on the armies and the factions follow it:

- The hobbits meet Gildor's Elves near Woodhall on 24 September, go by Crickhollow and Bombadil, and reach Bree on 29 September, where Strider joins them and the beds are a decoy. Meanwhile the Black Riders wander the Shire for weeks.
- They're attacked below Weathertop on 6 October. Glorfindel clears the Last Bridge on 11 October, meets them on the 13th, and the flood at the Ford on 20 October carries Frodo to Rivendell, where Elrond heals him on 24 October. The Nine ride back to Minas Morgul by the Gap of Rohan in November.
- Nothing happens from late November to late February. Then Théodred falls at the Fords on 25 February, Saruman's host breaks the Fords on 2 March and takes the Hornburg on 5 March, and nothing happens again until June.
- Frodo's will is spent on 1 June 3019. He walks by the High Pass and Dol Guldur to Barad-dûr, and the verdict for the Shadow comes on 6 July 3019. Everyone on the Free Peoples' side gives up between August and October, and the war ends on 13 January 3020 with no one left in Middle-earth to stand against the Shadow.

## Gaps that remain

- The Free Peoples' verdict can't come, and the design's check that a full budget spent well brings the Ring's destruction to about 40% can't be made, until the arcs from Rivendell to Mount Doom are written.
- Rohan's and Fangorn's hinges never roll in the whole world, so their reach is still the trial's ([the hinges](war-of-the-ring/anchors.md#the-hinges)).
- The things the chronicle shows, above, wait for a rule that capitalises an entry's first letter, for the arc of the Ring taken, and for the arc after the Road.
