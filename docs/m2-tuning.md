# Milestone 2 tuning

How the milestone scenario, `tests/LotrTactics.Tests/Fixtures/helms-deep/scenarios/helms-deep.json`, was tuned by batch runs (ticket 16), what it gives now, and why each value moved. The anchors themselves are described in [m2-anchors.md](m2-anchors.md), the scenario's cast, armies and starting battle values in [ticket 14](../.scratch/m2-helms-deep/issues/14-helms-deep-scenario-cast-armies-and-end-conditions.md), and milestone 1's tuning, the prior art, in [m1-tuning.md](m1-tuning.md).

## The targets

The user agreed them on 1 December 2026, before tuning started. Over seeds 1 to 1,000, and again over seeds 1,001 to 2,000, with no fate placements:

- The Hornburg holds, the canonical outcome, in 60–75% of runs. It must be the most common outcome and never certain.
- The Hornburg falls in 20–35% of runs.
- Time running out on 7 March 3019, together with any ending of the ending rule, ends at most 15% of runs.
- Fate's placements visibly move outcomes: lowering the dawn arrival raises how often the Hornburg falls, and lowering the Huorns lowers how often it holds.

The same day the user approved ticket 15's six anchors, with the base probabilities it drafted, as the starting point for tuning.

`HelmsDeepTargetTests` checks the shares on both seed ranges, and that Fate moves them. `BatchSpeedTests` checks that 1,000 runs finish in under a minute.

## Where it ended up

No fate placements, after the code review's fixes (see [below](#after-the-code-review)):

| Ending | Seeds 1–1,000 | Seeds 1,001–2,000 | Seeds 1–5,000 |
| --- | --- | --- | --- |
| The Hornburg holds | 65.0% | 67.1% | 65.2% |
| The Hornburg falls | 26.2% | 26.5% | 27.3% |
| Time runs out | 8.8% | 6.4% | 7.4% |

At the close of ticket 16, before the review, they were 65.3% / 25.8% / 8.9%, 67.3% / 26.2% / 6.5% and 65.4% / 27.1% / 7.5%.

No run ends by the ending rule: Rohan and the Free Peoples never lose all their characters in five days, and Saruman never leaves Isengard.

| Anchor (seeds 1–1,000) | Probability | Rolled | Fired | Fired when rolled |
| --- | --- | --- | --- | --- |
| The second battle of the Fords of Isen | 95% | 87.9% | 82.6% | 94.0% |
| Gandalf leaves the king to seek Erkenbrand | 95% | 82.2% | 77.9% | 94.8% |
| The Huorns gather at the mouth of the Deeping-coomb | 95% | 100.0% | 94.0% | 94.0% |
| Gandalf and Erkenbrand come at dawn | 95% | 76.2% | 73.8% | 96.9% |
| The Huorns swallow the broken host | 95% | 69.3% | 65.0% | 93.8% |
| The Hornburg is stormed in the night | 2% | 100.0% | 2.0% | 2.0% |

1,000 runs take about 2.5 s through the `batch` command, in a Release build and in the test suite's Debug build alike, against a limit of a minute.

### Where each ending comes from

The anchors decide the ending, as the spec asked (milestone 1's notes found its losses decided by the riders' search, which no anchor settled; here Fate has the deciding levers):

- **The Hornburg holds** only when all five canonical anchors fire and the storming doesn't. It holds on 4 March, the books' date, in every such run.
- **The Hornburg falls** in every run where help doesn't come at dawn, between 4 March (after the storming) and 7 March. Over seeds 1 to 1,000: in 121 runs the Fords anchor never rolls (the Westfold riders retreat instead of routing and take Erkenbrand with them, or Erkenbrand falls at the Fords), in 53 it rolls and misses, in 47 Gandalf doesn't ride off, in 24 help is rolled for and missed, and in the other 17 the Hornburg is stormed in the night, so help never comes (the storming fired in 20 runs in all; the other 3 were already without help).
- **Time runs out** when help comes but the host is not swallowed, because the Huorns never came (45 runs) or the swallowing missed (43 runs). The battle rules never break a host of 10,000 against the Hornburg's 3,000, so the reinforced defenders hold the siege until the date cap.

## What changed, and why

### The engine: the walls shelter the garrison's characters

Tickets 07 and 14 noted that the walls protected a garrison's armies but not its characters: Théoden behind the Hornburg's walls ran the same daily risk as Erkenbrand at the open Fords. Over seeds 1 to 1,000 Théoden was killed in 22.7% of runs, Gamling in 33.7% and Háma in 23.5%, even though most of the runs ended with the Hornburg holding; Éomer, Legolas and Gimli each died in about one run in ten of the long sieges that ran to the date cap.

Now, in a battle, the danger to a character of the place owner's side is divided by the same factor as the garrison's casualties, 1 + `fortificationsFactor` × fortifications (3 at the Hornburg). Besiegers get no shelter, nor does a company overrun at a place where its side has no army. `BattleRiskTests.TheWallsShieldTheGarrisonsCharactersAsTheyShieldItsArmiesButNotTheBesiegers` checks it, and design §9 and §16 record it.

It hardly moves the endings (seeds 1–1,000 are unchanged; seeds 1,001–2,000 moved by a run or two), since help at dawn, not the defenders' leaders, decides whether the Hornburg holds. But the losses read far better. Over seeds 1 to 1,000, with the final anchors:

| Killed | Before | After |
| --- | --- | --- |
| Théoden | 22.7% | 11.6% |
| Gamling | 33.7% | 24.3% |
| Háma | 23.5% | 14.3% |
| Éomer | 11.7% | 6.7% |
| Gimli | 12.0% | 6.7% |
| Legolas | 10.5% | 6.0% |
| Aragorn | 7.7% | 3.8% |
| Gandalf | 1.9% | 0.8% |

(The "before" column is with ticket 15's probabilities; the shelter alone, with those probabilities, gave nearly the same "after" numbers.) Most of the deaths that remain come on the day the Hornburg falls, when the defenders' armies break and the characters left are overrun. That is a fair price for losing the keep.

### The scenario data: three anchors from 90% to 95%

After the engine change the scenario gave the Hornburg holding in 55.4% and 57.0% of runs, falling in 29.5% and 30.3%, and time running out in 15.1% and 12.7%: below the floor for holding, and above the ceiling for time on the first range.

The Huorns gathering, the dawn arrival and the Huorns swallowing the host now each have a base probability of 95%, up from 90%. That took the Hornburg holding to 65.3% and 67.3%, the middle of its range on both seed ranges, with falling at about 26% and time at 7–9%.

The reasons:

- The canonical outcome needs all five book anchors to fire in a chain, so each anchor's probability multiplies into the holding share. At 90% the chain alone lost a third of the runs before the war itself (Erkenbrand's riders, the storming) had any say.
- The undecided share came almost entirely from the two Huorn anchors: help came, but no Huorns or no swallowing. Raising those two cut it from 15% to 8%. Raising the dawn arrival too moved runs from falling to holding.
- In the books, once Saruman's host was in the Deeping-coomb and Gandalf had found Erkenbrand, these three were as good as certain; the uncertainty belongs earlier, at the Fords, where the war decides it (12% of runs never give Gandalf an Erkenbrand to find).
- Fate keeps both levers. Lowering any of the three is as strong as before, and raising them is still worth a point when the outcome hangs on them.

The first two anchors stay at 95%, and the storming at 2%.

## What was tried and left alone

Each was measured on both seed ranges, one at a time, from the scenario after the engine change, with the three anchors at 95% unless the row says otherwise. These measurements predate the code review's fixes, which moved the shares by less than half a point.

| Tried | Holds / falls / time (1–1,000) | Holds / falls / time (1,001–2,000) | Why it was left |
| --- | --- | --- | --- |
| Ticket 15's probabilities, as they stood | 55.4 / 29.5 / 15.1 | 57.0 / 30.3 / 12.7 | Holding below 60%, time over 15%. |
| Only the two Huorn anchors at 95%, the dawn at 90% | 62.2 / 29.5 / 8.3 | 63.4 / 30.3 / 6.3 | Within the targets, but two points from the floor on the first range. |
| Ticket 15's probabilities, the Westfold riders at morale 60 (from 70) | 57.6 / 26.6 / 15.8 | 59.3 / 27.5 / 13.2 | They rout at the Fords more often, so Erkenbrand is cut off there more often, but it doesn't touch the undecided share. |
| Ticket 15's probabilities, the dawn costing the host 40 or 60 morale (from 20) | 55.4 / 29.5 / 15.1 | 57.0 / 30.3 / 12.7 | No effect. The host's morale falls only by the share of its strength lost, which against 10,000 is tiny, so it never breaks in the days left. Getting the dawn to rout the host by itself would need it to strip 80 morale or more, and the Huorns would then hardly matter. |
| The Hornburg's fortifications 5 (from 4) | 65.3 / 24.6 / 10.1 | 67.3 / 25.2 / 7.5 | Moves falls to time running out, not to holding. |
| The Hornburg's fortifications 6 | 65.3 / 16.7 / 18.0 | 67.3 / 17.0 / 15.7 | The keep often holds without help until the date cap: too many undecided. |
| The garrison's morale 85 (from 75) | 65.3 / 25.8 / 8.9 | 67.3 / 26.2 / 6.5 | No effect: without help it still falls, only a little later. |
| The Uruk-hai 6,000 and the Dunlendings 2,500 | 56.4 / 31.7 / 11.9 | 59.2 / 31.2 / 9.6 | Erkenbrand's riders more often fall back from the Fords instead of routing, so he is with them and not cut off, and there is no one for Gandalf to find. Also further from the books. |
| Casualty rate 0.08 (from 0.1) | 51.0 / 34.9 / 14.1 | 55.1 / 33.6 / 11.3 | The same at the Fords, for the same reason. |
| Battle danger 2 (the engine default; Helm's Deep has 1) | 57.9 / 33.8 / 8.3 | 60.3 / 33.8 / 5.9 | Erkenbrand falls at the Fords or in the Westfold far more often, which breaks the chain, and ticket 14's reason still holds: too many heroes die. |
| The Huorns 4,000 strong (from 2,000) | 65.3 / 25.8 / 8.9 | 67.3 / 26.2 / 6.5 | No effect: they hold Helm's Dike and never fight, since the host never goes to them. |
| The Fords and Gandalf's anchors at 97% too | 68.1 / 22.6 / 9.3 | 69.3 / 24.0 / 6.7 | Within the targets, but the uncertainty at the Fords is the war's own, and it doesn't need to shrink. |

So the battle values (strengths, morale, fortifications, casualty rate, danger) matter at the Fords, through where Erkenbrand ends up, and in how long the keep holds without help, but not in whether it holds. That is decided by the anchors, which is what Fate needs.

## Fate moves the outcome

With the scenario's own budget of 12 points, over seeds 1–1,000:

| Placement | Cost | Holds | Falls | Undecided |
| --- | --- | --- | --- | --- |
| None | 0 | 65.0% | 26.2% | 8.8% |
| The Huorns +10 (certain) | 1 | 69.2% | 26.2% | 4.6% |
| The Huorns −50 | 5 | 30.4% | 26.2% | 43.4% |
| The Huorns −100 (never) | 10 | 0.0% | 26.2% | 73.8% |
| Help at dawn +10 (certain) | 1 | 67.1% | 23.8% | 9.1% |
| Help at dawn −50 | 5 | 30.4% | 65.0% | 4.6% |
| Help at dawn −100 (never) | 10 | 0.0% | 100.0% | 0.0% |
| The swallowing −50 | 5 | 29.1% | 26.2% | 44.7% |
| The storming +50 | 5 | 30.4% | 64.6% | 5.0% |
| The Fords −50 | 5 | 30.0% | 65.8% | 4.2% |

`HelmsDeepTargetTests` checks that lowering the dawn arrival by 50 raises the share in which the Hornburg falls by at least 20 points, and that lowering the Huorns by 50 lowers the share in which it holds by at least 20 points. Keeping the Huorns away never makes the Hornburg fall: help still comes, and the siege runs on to the date cap.

## The other exit checks

- The golden runs, `HelmsDeepGoldenRunTests` (seed 1) and `HelmsDeepFateGoldenRunTests` (seed 1 with placements), were regenerated from the CLI. Seed 1 is unchanged. In the run with placements, Gamling is now killed on 6 March rather than taken, since the walls lower the danger he faces and so the chance of being overpowered rather than cut down, and the Fate account shows the Huorns rolling at 45% rather than 40%.
- `DawnAtTheHornburgTests.FatePlacementsOnTheDawnMoveHowOftenTheHornburgFalls` now asks that making help certain lowers the falls over seeds 1 to 200 by at least 1 point rather than 3: with help already at 95%, certainty spares the keep in only a few runs more (26% to 24%).
- Milestone 1's golden runs, target shares and speed check are unchanged.

## After the code review

The two-axis code review of milestone 2 led to these fixes (ticket 16's comments list them all). Those that touch the scenario or its outcomes:

- **The riders' march pace.** The spec has riders march faster than infantry, with a march pace below 1, but Théoden's éoreds marched at 1.5. The Westfold recipe timed Edoras to the Hornburg as the end of the journey from Fangorn, from the end of 2 March, so the leg took a day, while in the scenario the riders set out at the start of 2 March. The recipe now dates the ride from Edoras as a journey of its own, after Isengard's army's march so that the army keeps its own dates: Edoras to the Hornburg takes 2.0 days (edoras-westfold 1.7, westfold-helms-dike 0.2, helms-dike-hornburg 0.1), and westfold-fords-of-isen became 0.7 so that the army's march still takes a day to the Fords and two to the Hornburg. The éoreds march at 0.75 and still reach the Hornburg after a day and a half, on 3 March.
- **An army with two goals close together settles** instead of swinging between them, and **a company with the leaders of two armies marches with the newer army**, so that Gandalf stays with his footmen in the rare runs (about 0.4%) where Erkenbrand's riders survive. Every army here has one goal, and an army with one goal decides as before.
- **A battle an anchor empties ends that day.** When the Huorns swallow the host, the siege of the Hornburg now ends with its length and losses, and the batch counts the Uruk-hai and the Dunlendings broken, by removal, in every run where the Hornburg holds.

The endings moved by less than half a point on every range (the table above), well inside the targets, so no scenario value was retuned. The golden run for seed 1 gains the siege's ending and the closing lines of the armies that left the run, and the golden run with placements the closing lines of the routed armies; nothing else in them changed.

## Gaps that remain

- The host is never broken by battle: 10,000 against 3,000 loses too small a share of its strength in a round to lose much morale. So the Hornburg holds only through the swallowing anchor, and help without the Huorns always runs to the date cap. A rule that costs morale for being outnumbered or caught between two armies would let the battle itself decide more, but the spec's battle rules have none, and nothing in this slice needs one yet.
- Belief age is still ignored in army decisions (ticket 09). Nothing in the endings pointed to it: the host marches on the Hornburg, the defenders hold their places, and the run is over within five days, so sightings never grow old enough to matter. No age cut-off was added.

## Incidents

Ticket 07 of the incidents effort ([spec](../.scratch/random-events/spec.md), design §4.1) switched incidents on in the scenario, `"incidents": { "file": "../incidents/westfold.json", "dailyChance": 0.3, "cooldown": 5 }`, the same values as the road to Rivendell's ([m1-tuning.md](m1-tuning.md#incidents)). The targets were not changed, and no incident needed retuning: the anchors decide how Helm's Deep ends, and incidents only nudge strength and morale by a few points.

| Ending | Seeds 1–1,000 | Seeds 1,001–2,000 |
| --- | --- | --- |
| The Hornburg holds | 65.0% (65.0% without incidents) | 67.1% (67.1%) |
| The Hornburg falls | 25.9% (26.2%) | 26.2% (26.5%) |
| Time runs out | 9.1% (8.8%) | 6.7% (6.4%) |

Under the first rules (place incidents for whoever stood at a place, common ones able to come back to the same army), the daily chance was tried at 0.15, 0.3 and 0.4, and the shares were within a point of these each time. They still are under the rules the user settled on 2 December 2026, where place incidents go to those who come to a place and each common incident comes to an army or company at most once.

Fate's levers, over seeds 1–1,000: lowering the dawn arrival by 50 points raises the share of falls to 64.4% (65.0% without incidents), and lowering the Huorns by 50 lowers the share that holds to 30.4% (30.4%).

The run is short, about four days, and much of it is spent standing at the Hornburg, where nobody meets its place incidents, so a run sees 4.0 incidents on average (1 to 9). Each army or company meets about one to one and a half a week; the king's and Gamling's companies march with their armies and so meet none of their own. 1,000 runs take 2.7 s through the `batch` command in a Release build, against 2.2 s without incidents.

Seed 1, with and without placements, was re-pinned from the CLI. Without placements nothing but the incidents changes: the éoreds' riders go ahead for news and Erkenbrand spends a cold night in the Westfold, and the Hornburg holds on 4 March as before. With placements, wolf-riders also range ahead of the Uruk-hai; no incident touches an army's strength or morale, so the closing army lines are unchanged, and the run still runs out of time on 7 March. `HelmsDeep.Play`, which the anchor stories use, holds incidents off, as `Milestone.Play` does.
