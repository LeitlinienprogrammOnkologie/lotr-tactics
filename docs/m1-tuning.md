# Milestone 1 tuning

How the milestone scenario, `tests/LotrTactics.Tests/Fixtures/road-to-rivendell/scenarios/road-to-rivendell.json`, was tuned by batch runs (ticket 20, then again after the code review), what it gives now, and why each value moved. The anchors themselves are described in [m1-anchors.md](m1-anchors.md).

## The targets

The user left the target rates to the orchestrator (30 November 2026). Ticket 20 tuned to a first set; the orchestrator revised them after the code review, on the user's behalf, because they were inconsistent (see below). Over seeds 1 to 1,000, and again over seeds 1,001 to 2,000, with no fate placements:

- Frodo reaches Rivendell, the canonical outcome, in 60–75% of runs. It must be the most common outcome and never certain.
- The Ring is lost to the Enemy in 20–40% of runs.
- Time running out on 30 October 3018, together with any ending of the ending rule, ends at most 15% of runs.
- Every anchor the books need fires often enough to be the usual story when its preconditions arise.
- Fate's placements visibly move outcomes.

`MilestoneTargetTests` checks all of these, the shares on both seed ranges.

### Why the targets were revised

The first targets asked for Rivendell in 55–70% (aiming at about 60%) and the Ring lost in 15–30%. Almost no run ends a third way, so the two shares add up to nearly 100%, and the two ranges met only at exactly 70/30: ticket 20 had to sit on that corner, within a seed of both edges. The revised ranges keep the intent (the books' outcome is the usual one, never a certainty) and leave room on both sides.

The Ring-lost range was widened to 40% because the code review dropped `the-nine-at-the-ford`, which has no canonical basis, to a near-zero probability (design §3). It used to decide about a fifth of the losses; now nearly all of them come from riders falling upon the company, which the anchors don't settle.

Both seed ranges must meet the targets, so that they aren't met by one lucky range.

## Where it ended up

No fate placements:

| Ending | Seeds 1–1,000 | Seeds 1,001–2,000 | Seeds 1–5,000 |
| --- | --- | --- | --- |
| Frodo reaches Rivendell | 69.7% | 70.1% | 69.4% |
| The Ring is lost | 30.3% | 29.9% | 30.6% |
| Time runs out | 0.0% | 0.0% | 0.0% |

| Anchor (seeds 1–1,000) | Rolled | Fired | Fired when rolled |
| --- | --- | --- | --- |
| The Black Riders in the Shire | 100.0% | 88.1% | 88.1% |
| Strider joins the hobbits at Bree | 100.0% | 84.2% | 84.2% |
| The attack below Weathertop | 79.4% | 58.3% | 73.4% |
| Glorfindel's ride | 70.3% | 62.8% | 89.3% |
| The flood at the Ford of Bruinen | 45.6% | 38.9% | 85.3% |
| The Nine overtake Frodo at the Ford | 12.2% | 0.6% | 4.9% |

The five anchors from the books each fire in at least seven of every ten runs where they roll, so when the story reaches them they are the usual outcome. The Nine at the Ford, which leaves the books, almost never fires unless Fate raises it.

The journey the books tell (the Old Forest, the marshes, the Trollshaws, and the Ford of Bruinen on 20 October before the flood carries Frodo to Rivendell) comes up in 278 of the first 1,000 runs.

### Where the losses come from

Of the 303 runs in seeds 1–1,000 that lose the Ring, 6 lose it to the Nine at the Ford. The other 297 are riders falling upon the company and taking Frodo: 97 at Weathertop, 91 on the Road from Weathertop to the Last Bridge, 60 at Bree, 25 on the way from Bree into the marshes, 17 on the Road from Bree to Weathertop and 7 from the marshes to Weathertop.

The way the hobbits go still matters most:

| Way to Bree / from Bree | Runs | Ring lost |
| --- | --- | --- |
| Old Forest / marshes | 695 | 24.7% |
| Old Forest / Road | 186 | 51.6% |
| Bridge and Road / marshes | 109 | 28.4% |
| Bridge and Road / Road | 10 | 40.0% |

On the Road the hobbits now nearly always pass Strider at Bree in the middle of a day and he joins them there before they leave, so the Bridge way mostly ends in the marshes too. The Old Forest way reaches Bree at the end of a day; when Strider's anchor misses, they keep to the Road and lose the Ring in half the runs.

## What changed, and why

### The engine, in the review fixes

None of these was a tuning choice, but together they moved the shares, so they are listed here. Seeds 1–1,000 gave Rivendell 69.9% and the Ring lost 29.9% after ticket 20; after the fixes, before re-tuning, they gave 76.7% and 23.3% (76.9% and 23.1% on seeds 1,001–2,000).

- **Only a company that wants an encounter starts one.** Hobbits who spot riders no longer fall upon them; they only learn where they are.
- **An anchor at a place takes effect while the company is there.** Strider joins the hobbits in Bree before they set out, so his preference for the marshes steers them off the Road. Weathertop now teaches Mordor that Frodo is at Weathertop, rather than on the road beyond it.
- **A company sees a day along the routes from a place** (`"detection": { "reach": 1 }`), so the hunted can see riders coming and caution turns them aside: where no anchor tells the hobbits where riders are, about one run in ten takes another way because of what Strider and the hobbits have seen (`HobbitsCautionTests`). The riders gain more from the reach than the hobbits do: with half a day of reach, only 16% of runs lose the Ring.
- **The Nine overtake Frodo at the Ford, 40% to 2%.** It has no canonical basis (design §3). It decided 5.7% of runs; it now decides 0.6%.
- **The contest curve's steepness, 0.5, is now scenario data** (`"contests": { "steepness": 0.5 }`), unchanged.

### The scenario data, re-tuned

- **The Nazgûl search more widely, 1 to 2.5 travel days for each day a sighting is stale.** Every hunt goal in the scenario, the Witch-king's riders' from the start and the Black Riders' once an anchor sets them hunting, has `"searchWidening": 2.5`. Travel days are counted at a walker's pace, and the Nine ride: once they have lost the scent, the circle they sweep should grow faster than a hobbit could walk out of it. This took Rivendell from 76.7% to 69.7% on seeds 1–1,000 and from 76.9% to 70.1% on seeds 1,001–2,000, the middle of the range on both, with the Ring lost at about 30%.

## What was tried and left alone

Each was measured on both seed ranges, one at a time or as noted, from the shares after the review fixes (Rivendell 76.7% / 76.9%).

| Tried | Rivendell (1–1,000 / 1,001–2,000) | Why it was left |
| --- | --- | --- |
| The Witch-king's perception 7 to 8 | 73.1% / 72.6% | Mordor's eyes see a Ring-wearer better; against perception 8 Frodo would never find the Ring worth putting on, and that part of the story would vanish. |
| As above, and Pippin's stealth 6 to 5 | 70.9% / 70.7% | Met the targets, but a hobbit would then hide no better than a rider, and the Ring would still never be worn. |
| Pippin's stealth 6 to 5 alone | 74.2% / 74.0% | Too close to the ceiling, and the same objection. |
| Every rider's perception +1 | 73.7% / 72.8% | The Ring-wearing objection again. |
| The riders' perception 7, the Witch-king's 7 | 77.3% / 77.1% | Moves the wrong way. |
| The riders' stealth 6 | 76.7% / 76.9% | No effect. |
| Detection reach 1.5 days | 76.0% / 76.7% | Hardly moves it. |
| Detection reach 0.5 days | 83.7% / 84.6% | Further from the target. |
| Search widening 1.5 | 76.1% / 76.0% | Not enough. |
| Search widening 2 | 71.9% / 72.6% | Within the range, but 3 points under the ceiling at best. |
| Search widening 3 | 67.1% / 69.9% | Within the range, but the two seed ranges part by nearly 3 points. |
| The riders riding for a sighting up to 3 or 4 days old, not 2 | 76.9% / 76.9% | Hardly moves it. |
| Strider joining at 80% | 76.6% / 77.4% | Hardly matters, and the books need him. |
| The Black Riders in the Shire at 85% | 76.5% / 76.8% | Hardly matters, and the books need it. |
| Weathertop at 65% or 85% | 77.1% / 77.5%, 76.5% / 76.4% | Hardly matters. |
| Glorfindel's ride at 85%, the flood at 80% | 76.6% / 76.9% | With the Nine near zero, the Ford hardly decides the run. |
| The hobbits' caution, each hunter counting 1 day, not 2 | 76.7% / 76.9% | No effect on the shares. |

## Fate moves the outcome

With the scenario's own budget of 12 points, over seeds 1–1,000:

- Raising the Nine at the Ford by 50 points (5 fate points) raises the Ring-lost share from 30.3% to 37.5%: wherever the flood fails, the Nine now take him.
- Lowering Weathertop by 70 points (7 fate points) lowers it to 27.3%: without the attack, Mordor doesn't learn that Frodo is at Weathertop, and nothing sends the riders after him on a fresh sighting.
- Lowering the flood by 50 no longer moves it (30.5%): with the Nine near zero, a missed flood mostly lets Frodo walk on to Rivendell a day or so later.

Most losses now come from riders falling upon the company, which no anchor settles, so Fate moves the share lost less in that direction than towards losing the Ring. `MilestoneTargetTests` checks that raising the Nine moves the share by at least five points and that lowering Weathertop lowers it by at least two.

## The other exit checks

- The golden run, `RoadToRivendellTests.TheGoldenRunPinsTheChronicle`, pins seed 1's chronicle, and `FateGoldenRunTests` the same seed with placements. Both were regenerated from the CLI after the review fixes: seed 1 now takes the Bridge and the Road, is joined by Strider in Bree before leaving it, goes by the marshes, Weathertop on 6 October, the Last Bridge on 13 October and the Trollshaws to the Ford on 20 October, and, with no Glorfindel there to bring the flood, walks on to Rivendell on 21 October. They were re-pinned again when incidents were switched on ([below](#incidents)).
- The speed check, `BatchSpeedTests`, plays 1,000 runs of the milestone scenario through the `batch` command in a few seconds in a Debug build, against a limit of a minute.

## Gaps that remain

- Still no third way for a run to end in practice: time ran out in none of 5,000 runs. A killed Frodo's companions now take up the Ring and carry it on, but the scenario's end condition asks for Frodo himself at Rivendell, so such a run would play on to 30 October; it hasn't happened in 5,000 seeds.
- Riders who meet the company still take Frodo almost every time: a hobbit's prowess of 3 against a rider's 8 or 9 rarely escapes. Losses are set by how often riders find the company, which is why the riders' search, not the anchors, was the lever.

## Incidents

Ticket 07 of the incidents effort ([spec](../.scratch/random-events/spec.md), design §4.1) switched incidents on in the scenario, `"incidents": { "file": "../incidents/road-to-rivendell.json", "dailyChance": 0.3, "cooldown": 5 }`, and rechecked the targets above. The targets themselves were not changed.

### Where it ended up

No fate placements:

| | Seeds 1–1,000 | Seeds 1,001–2,000 |
| --- | --- | --- |
| Frodo reaches Rivendell | 69.0% (69.7% without incidents) | 70.3% (70.1%) |
| The Ring is lost | 31.0% (30.3%) | 29.7% (29.9%) |
| Time runs out | 0.0% | 0.0% |

Fate's levers, over seeds 1–1,000: raising the Nine by 50 points raises the share lost by 7.0 points (7.2 without incidents), and lowering Weathertop by 70 lowers it by 2.4 points (3.0). Over five seed ranges, 1 to 5,000, the Weathertop lever averages 2.0 points, against 2.2 without incidents.

A run sees 18 incidents on average (1 to 32). Per week in the run, the hobbits meet 1.8, the two companies of riders 1.4 and 1.2, and Strider and Glorfindel, who mostly wait, 0.8 and 0.6: a company that waits meets only common incidents for places, each once. 1,000 runs take 6.8 s through the `batch` command in a Release build, against 5.0 s without incidents.

### What was tried

Under the first rules, when place incidents went to whoever stood at a place at the end of the day and a common incident could come to the same company again:

| Tried (seeds 1–1,000 / 1,001–2,000) | Ring lost | Weathertop lever | Verdict |
| --- | --- | --- | --- |
| No incidents | 30.3% / 29.9% | 3.0 | The baseline. |
| Daily chance 0.15, the spec's starting value | 29.5% / 27.7% | | About one incident a week per company: fewer than the ticket's "a few a week". |
| Daily chance 0.3, the files as drafted | 38.3% / 37.2% | | Two a week, but the Ring is lost far more often, near the target's ceiling of 40%. |
| Daily chance 0.4, as drafted | 46.2% / 45.1% | | Frodo falls below his floor of 60%. |
| 0.3, without any giveAway | 26.1% / 23.6% | | GiveAway carries the whole shift: a sighting sets every rider hunting. Without it, the rest of the incidents favour the hobbits a little. |
| 0.3, without learning for the riders | 36.1% / 35.6% | | Learning moves the share by about two points. |
| 0.3, *campfire smoke* at weight 0.1, not 0.5 | 32.0% / 30.6% | 1.8 | The common incident that gives the hobbits away on any route, every few days. Back near the baseline, but Fate's Weathertop lever falls below the two points the targets ask. |
| …and *blistered feet* without its delay | 32.6% / 30.8% | 3.0 | The lever is back. Over five seed ranges it averages 2.4, against 1.3 with the delay. Taking every other delay of the good side away, the place incidents' among them, moved it far less (1.4); halving the half-day delays, or shortening the rain's, hardly moved it. |
| …and *blistered feet* only on a route | 29.4% / 30.0% | 2.4 | Kept. Blisters at a place made no sense (Glorfindel got them resting in Rivendell), and the shares came back to the baseline. |
| Daily chance 0.35 with the giveAways softened | 35.2% / 35.3% | | Too many sightings again. |
| Cooldown | | | Left at 5: with 9 common incidents it keeps the commonest ones, such as rain, from recurring every day. |

A delay of any size usually costs a company a whole day's arrival, because companies move a day at a time and most routes are a whole number of days long. That is likely why a delay that can strike every few days moved the Weathertop lever, and why smaller delays didn't help.

After the user read those chronicles, on 2 December 2026, place incidents went to those who come to a place instead, and common incidents to each company at most once ([docs/incidents.md](incidents.md), "Changed after your first review"). With the data as settled above:

| Tried (seeds 1–1,000 / 1,001–2,000) | Ring lost | Weathertop lever | Verdict |
| --- | --- | --- | --- |
| Daily chance 0.3 | 31.0% / 29.7% | 2.4 (2.0 over 5,000 seeds) | Settled. |
| Daily chance 0.35 | 34.0% / 32.1% | 3.1 (2.1) | More incidents, but the Ring is lost more often, further from the baseline. |

Under the new rules nobody meets the same incident twice, and place incidents go only to companies on the move: 4.9 a run, against 1.8 under the first rules, while companies that waited all day had met 4.7.

### Golden runs

Seed 1, with and without placements, was re-pinned from the CLI. Without placements the hobbits take the same way as before: the Bridge, Bree, where Strider joins them, the marshes, Weathertop, the Last Bridge and the Ford. Rain on the first day puts them a day behind in the Shire and in the marshes, but they come to Bree on 29 September, Weathertop on 6 October and Rivendell on 21 October, as before. Between the old entries come 17 incident entries: rain, sun and blisters for the hobbits, a passing traveller's news for each company, a night of bad dreams for Glorfindel in Rivendell, and for the riders frightened folk, shutters closing in Bree, lame horses, rain, and news from a carter at Frogmorton, travellers at the Bridge and a pedlar in Bree.

The anchor stories (`WeathertopTests`, `StriderAtBreeTests` and the like) play the scenario with incidents held off (`Milestone.Play`), so that what an anchor does isn't muddied by incidents drawn at random. The targets, Fate's levers in `MilestoneTargetTests`, the golden runs and the snapshot tests play it with incidents on.
