# Milestone 1 tuning

How the milestone scenario, `data/scenarios/road-to-rivendell.json`, was tuned by batch runs (ticket 20, then again after the code review), what it gives now, and why each value moved. The anchors themselves are described in [m1-anchors.md](m1-anchors.md).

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

- The golden run, `RoadToRivendellTests.TheGoldenRunPinsTheChronicle`, pins seed 1's chronicle, and `FateGoldenRunTests` the same seed with placements. Both were regenerated from the CLI after the review fixes: seed 1 now takes the Bridge and the Road, is joined by Strider in Bree before leaving it, goes by the marshes, Weathertop on 6 October, the Last Bridge on 13 October and the Trollshaws to the Ford on 20 October, and, with no Glorfindel there to bring the flood, walks on to Rivendell on 21 October.
- The speed check, `BatchSpeedTests`, plays 1,000 runs of the milestone scenario through the `batch` command in a few seconds in a Debug build, against a limit of a minute.

## Gaps that remain

- Still no third way for a run to end in practice: time ran out in none of 5,000 runs. A killed Frodo's companions now take up the Ring and carry it on, but the scenario's end condition asks for Frodo himself at Rivendell, so such a run would play on to 30 October; it hasn't happened in 5,000 seeds.
- Riders who meet the company still take Frodo almost every time: a hobbit's prowess of 3 against a rider's 8 or 9 rarely escapes. Losses are set by how often riders find the company, which is why the riders' search, not the anchors, was the lever.
