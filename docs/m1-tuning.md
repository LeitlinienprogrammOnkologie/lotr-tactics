# Milestone 1 tuning

How the milestone scenario, `data/scenarios/road-to-rivendell.json`, was tuned by batch runs (ticket 20), what it gives now, and why each value moved. The anchors themselves are described in [m1-anchors.md](m1-anchors.md).

## The targets

The user left the target rates to the orchestrator (30 November 2026). Over at least 1,000 seeds with no fate placements:

- Frodo reaches Rivendell, the canonical outcome, in 55–70% of runs, aiming for about 60%. It must be the most common outcome and never certain.
- The Ring is lost to the Enemy in 15–30% of runs.
- Time running out on 30 October 3018, together with any ending of the ending rule, ends at most 15% of runs.
- Every anchor the books need fires often enough to be the usual story when its preconditions arise.
- Fate's placements visibly move outcomes: lowering the flood at the Ford raises how often the Ring is lost.

`MilestoneTargetTests` checks all of these on seeds 1 to 1,000.

## Where it ended up

Seeds 1 to 1,000, no fate placements:

| Ending | Runs | Before tuning |
| --- | --- | --- |
| Frodo reaches Rivendell | 69.9% | 63.7% |
| The Ring is lost | 29.9% | 36.1% |
| Time runs out | 0.2% | 0.2% |

| Anchor | Rolled | Fired | Fired when rolled |
| --- | --- | --- | --- |
| The Black Riders in the Shire | 100.0% | 88.1% | 88.1% |
| Strider joins the hobbits at Bree | 94.2% | 79.4% | 84.3% |
| The attack below Weathertop | 82.0% | 59.3% | 72.3% |
| Glorfindel's ride | 75.9% | 67.5% | 88.9% |
| The flood at the Ford of Bruinen | 46.7% | 40.2% | 86.1% |
| The Nine overtake Frodo at the Ford | 13.0% | 5.7% | 43.8% |

The five anchors from the books each fire in at least seven of every ten runs where they roll, so when the story reaches them they are the usual outcome. The Nine at the Ford, which leaves the books, fires in fewer than half.

Over 5,000 seeds the same values give Rivendell 70.7%, the Ring lost 29.1% and time out 0.2%; seeds 1,001 to 2,000 alone give 71.5% and 28.5%. A batch of 1,000 runs moves by about a point and a half either way from seed range to seed range.

The journey the books tell (the Old Forest, the marshes, the Trollshaws, and Rivendell on 20 October) now comes up in 316 of the 1,000 runs, up from 244.

### Where the losses come from

Of the 299 runs that lose the Ring, 56 lose it to the Nine at the Ford. The other 243 are riders falling upon the company and taking Frodo: 96 at Weathertop, 65 on the Road from Weathertop to the Last Bridge, 41 on the Road from Bree to Weathertop, 36 at Bree, and 5 elsewhere.

The way the hobbits go matters most. When the Black Riders' anchor turns them into the Old Forest and Strider leads them through the marshes, they lose the Ring in about one run in five; when they go by the Old Forest but then keep to the Road from Bree, about two in five; when they take the Bridge and the Road all the way, six in ten.

### Why Rivendell is at the top of its range

A run of this scenario practically always ends in one of two ways: Frodo reaches Rivendell or the Ring is lost. Nothing in milestone 1 holds the hobbits back long enough for time to run out, so that happens only in odd runs (twice in 1,000: once when Frodo is slain but no rider is left free to take the Ring, once when Strider has won the Ring back from a rider). The two main shares therefore add up to 99.8%, and the two ranges meet only where Rivendell is 70% and the Ring lost 30%. The scenario is tuned to that corner: aiming for 60% at Rivendell would need about a tenth of runs to end some third way, and milestone 1 has none.

The exit check sits within a seed of both edges on seeds 1 to 1,000, and over 5,000 seeds Rivendell's share is about three quarters of a point above 70%. Any change to the engine or the scenario that moves even a few runs will need the scenario re-tuned, or the ranges widened.

## What changed, and why

Only anchor probabilities changed. Design §13 says the anchors are where the game's feel lives, and ticket 19 pointed at the anchors around the Ford as the place to start.

- **The Black Riders in the Shire, 85% to 90%.** When it fails, the hobbits take the Bridge and the Road, and lose the Ring in six runs out of ten. In the books there was no doubt that the riders were in the Shire; what the anchor decides is whether word of them reaches the hobbits at Crickhollow in time to send them into the Old Forest. Raising it makes the way the books tell the usual story by a wider margin, and still leaves one run in ten on the Road. This took about one point off the loss rate.
- **Glorfindel's ride, 80% to 90%.** Elrond sent him out on purpose and he had cleared the Bridge by 11 October, so the uncertain part is only whether he meets the company, not whether he rides. The flood needs him at the Ford, so this anchor decides how often the chase can end as it does in the books.
- **The flood at the Ford of Bruinen, 80% to 85%.** This is Elrond's power at the edge of his own land, once Frodo and Glorfindel are at the Ford with the Nine behind them. It should fail rarely.
- **The Nine overtake Frodo at the Ford, 50% to 40%.** It is the one anchor that leaves the books. It keeps the Ford dangerous when the flood fails, but a turn away from the books should be less likely than not when it rolls. It is also the finest lever on the loss rate: it decides the 5.7% of runs lost at the Ford.

Together the last three took about five points off the loss rate.

## What was tried and left alone

Each of these was measured over the same 1,000 seeds, one at a time, against the values before tuning.

| Tried | Ring lost | Why it was left |
| --- | --- | --- |
| Sam's and Pippin's stealth from 6 to 7 | 36.1% to 34.5% | Ticket 19's cast has a rider see about as well as a hobbit hides, and the anchors were enough. |
| Every hobbit's stealth 8 | to 29.7% | Makes hobbits as hard to spot as Strider. |
| Riders' perception 5, the Witch-king's 6 | to 33.0% | Same reason as the hobbits' stealth. |
| The Witch-king's riders starting at Bree | to 28.7% | Strider then joins less often, because the riders meet the hobbits at Bree first. |
| The Witch-king's riders starting at the Last Bridge | to 44.4% | Far worse. |
| The hobbits' caution, hunters counting 4 days or heeded for 4 days | no change | See below. |
| Strider joining at 95% | to 35.9% | Hardly matters; see below. |
| Weathertop at 85% | to 37.3% | More chases to the Ford, so more losses there. 75% already makes it the usual story. |

The hobbits' caution made no difference at all. The Free Peoples only learn where a rider is when the two companies meet, and that same day the encounter settles things, so caution only ever acts on the belief that the Black Riders' anchor plants at Crickhollow, which the current weight already heeds.

Strider joining matters little because a company arriving at a place part way through a day travels on the same day, so on the Road the hobbits leave Bree before he joins and he can't steer them into the marshes (a known engine gap).

## Fate moves the outcome

With the scenario's own budget of 12 points, over the same 1,000 seeds:

- Lowering the flood at the Ford by 50 points (5 fate points) raises the Ring-lost share from 29.9% to 40.9%.
- Lowering Weathertop by 70 points (7 fate points) lowers it to 20.6%, since without the wound no one chases Frodo to the Ford.

`MilestoneTargetTests` checks that each moves the share by at least five points.

## The other exit checks

- The golden run, `RoadToRivendellTests.TheGoldenRunPinsTheChronicle`, pins seed 1's chronicle. Regenerated after tuning, it came out unchanged: seed 1's draws fall on the same side of every moved probability, so it is still the Road, Strider, Weathertop, no Glorfindel and the Nine at the Ford.
- The speed check, `BatchSpeedTests`, plays 1,000 runs of the milestone scenario through the `batch` command in about 2 seconds in a Debug build, against a limit of a minute.

## Gaps that made tuning harder

- No third way for a run to end, so the canonical outcome can't be brought down towards 60% without the loss rate going above its range (see above).
- Riders who meet the company take Frodo almost every time: a hobbit's prowess of 3 against a rider's 8 or 9 rarely escapes. Most losses come from these meetings, which the engine settles, not the anchors.
- When both companies spot each other, the chronicle may say the hobbits "fall upon" the riders, although they are the ones taken.
- On the Road the hobbits leave Bree before Strider's anchor can join them, which weakens his anchor as a lever.
