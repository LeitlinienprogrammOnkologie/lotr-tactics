# Milestone 1 anchors, for review

The anchors of the milestone scenario, `tests/LotrTactics.Tests/Fixtures/road-to-rivendell/scenarios/road-to-rivendell.json`, are where the game's feel lives (design §13), so they are listed here for review. Each one rolls once, on the first day all its preconditions hold, and fires if its draw falls below its probability (design §4). Fate shifts that probability at 1 point per 10 percentage points, from a budget of 12.

Each anchor's starting probability is the one every run starts from, before Fate moves it. Ticket 20 tuned four of them by batch runs, and the code review set the Nine at the Ford near zero; [m1-tuning.md](m1-tuning.md) gives the targets, the numbers and the reasons. A test (`AnchorReviewListTests`) checks that this list names every anchor in the scenario's order, with its starting probability and the anchors it depends on, so change both together.

## The cast in brief

The anchors lean on the people they act on, so here is what drives them.

- **The hobbits** (Frodo, Sam, Merry, Pippin) set out from Hobbiton for Rivendell, each with that one goal. They are poor fighters (prowess 3 or 4) but hard to spot (stealth 6 or 7). They are cautious: a route's danger counts 0.1 of a day per point, and every rider they believe is near a route, from a sighting no more than 2 days old, counts 2 days. They lean towards the way they planned through Buckland (the lanes to Woodhall, the short cut and the ferry, at 0.7 of their length), and a little towards the Old Forest (0.8), which is still the longer way to Bree unless the Road is watched. Every company sees a day's travel along the routes from the place it stands at, so the hobbits can see riders coming before they meet. Frodo's will starts at 85, so the Ring's drain of half a point a day can't spend it before 30 October.
- **Strider** waits at Bree. He fights almost as well as a rider (prowess 8), is the hardest to spot (stealth 8) and sharp-eyed (perception 8), so what he sees of the riders on the roads around Bree the hobbits know too. He leans towards the wild ways: the Midgewater Marshes (0.8) and the Trollshaws (0.85).
- **Glorfindel** stays in Rivendell unless he rides out. He outfights any of the Nine (prowess 10).
- **The Nine** (Mordor) ride in two companies. Four Black Riders wait at Hobbiton with no hunt until word of Frodo reaches them. The Witch-king and four more ride from Weathertop, hunting the Ring from the first day on whatever Mordor believes. Once a sighting has gone stale they search around it, 2.5 travel days further out for each day, since they ride. They fall upon a company only to take the Ring from the one Mordor believes holds it, so they pass Strider or Glorfindel by. Riders have prowess 8 (the Witch-king 9) and perception 6 (the Witch-king 7), so a rider spots a hobbit about half the time when they meet. Mordor starts out believing that Frodo holds the Ring, but not where he is.

## 1. The Black Riders in the Shire (`black-riders-in-the-shire`)

- **Preconditions:** Frodo is at Crickhollow, on or before 1 October 3018.
- **Starting probability:** 90% (85% before tuning)
- **Effects:**
  - The Free Peoples come to believe that the four Black Riders of the Shire are at the Brandywine Bridge.
  - Mordor comes to believe that Frodo is at Crickhollow.
  - The four riders at Hobbiton give up waiting and hunt the Ring.
- **Depends on:** nothing.
- **Why:** In the books the hobbits leave Crickhollow by the Old Forest because they fear the Road and the Bridge are watched, while the Gaffer's talk sends the riders to Buckland, so one piece of news turns both sides at once.

If it fires, the hobbits go into the Old Forest the next morning, and the riders reach Crickhollow a day or so behind them. If it doesn't, the hobbits take the Bridge and the Road to Bree, and the four riders sit at Hobbiton until Weathertop.

## 2. Strider joins the hobbits at Bree (`strider-joins-at-bree`)

- **Preconditions:** Frodo and Strider are both at Bree.
- **Starting probability:** 85%
- **Effects:**
  - Strider joins Frodo's company.
  - Strider's goal becomes reaching Rivendell, weighted 4: as guide, his judgement of the way outweighs any one hobbit's.
- **Depends on:** nothing.
- **Why:** The hobbits accepting a stranger's guidance at the inn was a real choice in the books, and without him they would most likely have kept to the Road.

The anchor takes effect while the hobbits are at Bree, even when they come by the Road part way through a day and would travel on, so Strider joins them before they choose their way on. With Strider the company leaves Bree for the Midgewater Marshes and, after the Last Bridge, the Trollshaws. Without him the hobbits keep to the Road, where the Witch-king's riders are more likely to meet them.

## 3. The attack below Weathertop (`weathertop`)

- **Preconditions:** Frodo is at Weathertop.
- **Starting probability:** 75%
- **Effects:**
  - Frodo's will drops by 30, from the wound of the cursed blade.
  - Mordor learns where Frodo truly is.
  - The four riders of the Shire hunt the Ring, if they weren't already.
- **Depends on:** nothing, though Fate can lower it to spare Frodo the wound, which also keeps him safe at the Ford (anchor 6 needs this one).
- **Why:** Weathertop is the moment the Enemy finally finds the Ring-bearer, and the wound is what makes the chase to the Ford so desperate.

The anchor narrates riders of the Nine who need not be the ones on the map. It takes effect when the company comes to Weathertop with time left in the day, so Mordor learns that Frodo is at Weathertop even if the company goes on from it; if the company comes there just as the day ends, the anchor rolls after the day's encounters, and a Frodo the Witch-king's riders have taken by then can't be wounded by it.

## 4. Glorfindel's ride (`glorfindels-ride`)

- **Preconditions:** Frodo is at the Last Bridge, on or after 11 October 3018.
- **Starting probability:** 90% (80% before tuning)
- **Effects:**
  - Glorfindel joins Frodo's company.
- **Depends on:** nothing, but the flood at the Ford (anchor 5) needs Glorfindel there.
- **Why:** Elrond sent riders out along the Road when he heard the hobbits were on their way, and Glorfindel cleared the Bridge on 11 October, so he can meet them there or later.

Every way to the Ford crosses the Last Bridge, so the anchor can roll whichever way the company goes. In the books he found them on 18 October beyond the Trollshaws; meeting them at the Bridge keeps the anchor independent of the route.

## 5. The flood at the Ford of Bruinen (`ford-of-bruinen`)

- **Preconditions:** Frodo and Glorfindel are at the Ford of Bruinen, and `weathertop` has fired.
- **Starting probability:** 85% (80% before tuning)
- **Effects:**
  - Frodo is carried on to Rivendell, which ends the run that day.
  - The Nine are swept away: all nine lose their goals.
- **Depends on:** `weathertop` (only a hunted Frodo needs the flood) and Glorfindel being in the company (`glorfindels-ride`).
- **Why:** The flood is Elrond's power answering the Nine at the very edge of his land, the canonical end of the chase, and it brings Frodo to Rivendell on 20 October as in Appendix B.

## 6. The Nine overtake Frodo at the Ford (`the-nine-at-the-ford`)

- **Preconditions:** Frodo is at the Ford of Bruinen, `weathertop` has fired, and `ford-of-bruinen` has not fired.
- **Starting probability:** 2% (50% before ticket 20's tuning, 40% after it)
- **Effects:**
  - Frodo's will drops by 60, from the Witch-king's command. Together with the wound from Weathertop that spends it, so he claims the Ring and the run ends with it lost to the Enemy.
- **Depends on:** `weathertop` having fired, and `ford-of-bruinen` having missed or never rolled, which it does when Glorfindel isn't there.
- **Why:** In the books the Nine never overtake Frodo: he crosses before they reach him, and the flood takes them. The danger is canonical (wounded, he nearly obeyed the Witch-king's command at the Ford), but its coming true is not, so this is an event with no canonical basis. Design §3 gives such an event a near-zero base probability that Fate can raise, and so it starts at 2%. Fate can make it the usual outcome when the flood fails: +50 percentage points cost 5 of the 12 fate points.

It is listed straight after the flood, so on the day Frodo reaches the Ford the flood rolls first. Without Weathertop no one is close behind him, so neither anchor rolls and he walks the last day and a half to Rivendell, arriving on 22 October.

## How the anchors chain

- Crickhollow (1) decides the way to Bree, and Bree (2) the way to Weathertop and on to the Ford.
- Weathertop (3) is the hinge: without it, neither the flood (5) nor the Nine (6) can roll.
- At the Ford the flood (5) needs Glorfindel's ride (4), and the Nine (6) roll only where the flood didn't come. Left at its near-zero start, the Nine hardly ever overtake Frodo, so a missed flood mostly just lets him walk on to Rivendell; Fate raising the Nine is what makes the Ford deadly.

## What 1,000 seeds give with these values

Seeds 1 to 1,000, with no fate placements (`lotr-tactics batch tests/LotrTactics.Tests/Fixtures/road-to-rivendell/scenarios/road-to-rivendell.json`). The last column is how often the anchor fired in the runs where it rolled.

| Anchor | Rolled | Fired | Fired when rolled |
| --- | --- | --- | --- |
| The Black Riders in the Shire | 100.0% | 88.1% | 88.1% |
| Strider joins the hobbits at Bree | 100.0% | 84.2% | 84.2% |
| The attack below Weathertop | 79.4% | 58.3% | 73.4% |
| Glorfindel's ride | 70.3% | 62.8% | 89.3% |
| The flood at the Ford of Bruinen | 45.6% | 38.9% | 85.3% |
| The Nine overtake Frodo at the Ford | 12.2% | 0.6% | 4.9% |

Frodo reaches Rivendell in 69.7% of runs and the Ring is lost in 30.3%; time never runs out. Seeds 1,001 to 2,000 give 70.1% and 29.9%. Only 6 of the 303 losses come from the Nine at the Ford; the rest are riders falling upon the company at Weathertop, on the Road from Weathertop to the Last Bridge, at Bree, or on the ways out of Bree. After ticket 20's tuning, before the code review, the shares were 69.9%, 29.9% and 0.2%, with about a fifth of the losses at the Ford.
