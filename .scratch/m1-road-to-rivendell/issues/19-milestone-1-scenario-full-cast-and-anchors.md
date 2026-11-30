# 19: Milestone 1 scenario: the full cast and its anchors

**What to build:** The milestone's scenario on the imported map (design §14). The cast is Frodo, Sam, Merry, Pippin, Strider, the Nazgûl and Glorfindel, with ratings, pools, goals and route preferences drawn from the books. There are four to six anchors: the Black Riders in the Shire, Strider at Bree, Weathertop, Glorfindel's ride, and the Ford of Bruinen. The run ends when the Ring-bearer reaches Rivendell, the Ring is lost to the enemy, or 30 October 3018 arrives.

**Blocked by:** 05, 11, 15, 16, 17, 18

**Status:** done

- [x] All content is data and written in our own words. No text is quoted from the books (design §13).
- [x] Each anchor has preconditions, a base probability, effects and a chronicle template. Anchors that depend on others say so, for example the Ford of Bruinen following Weathertop.
- [x] A single CLI run produces a readable chronicle from 23 September to an ending.
- [x] A list of the anchors with their preconditions and starting probabilities is written for the user to review, because that's where the game's feel lives.

## Comments

**Done (agent):**

- Scenario `data/scenarios/road-to-rivendell.json`, evolved in place. Cast: the four hobbits (goal: reach Rivendell; cautious; leaning towards the Buckland lanes at 0.7 and the Old Forest at 0.8), Strider at Bree (goal: Bree until he joins; leaning towards the marshes at 0.8 and the Trollshaws at 0.85), Glorfindel at Rivendell, and the Nine in two companies: four Black Riders waiting at Hobbiton (goal: Hobbiton) and the Witch-king's riders (him and four more) hunting the Ring from Weathertop. Ratings and pools are in the file and summed up in `docs/m1-anchors.md`; every companion of Frodo has a goal and a will of 70 or more, so the lure never wins.
- Anchors, in order: `black-riders-in-the-shire` (85%), `strider-joins-at-bree` (85%), `weathertop` (75%), `glorfindels-ride` (80%), `ford-of-bruinen` (80%, needs `weathertop` and Glorfindel there), `the-nine-at-the-ford` (50%, needs `weathertop` and no flood). The review list is `docs/m1-anchors.md`, and `AnchorReviewListTests` keeps it in step with the scenario.
- End conditions: `frodo-reaches-rivendell`, `ring-lost` (held by the evil side, so also a Frodo who claims it), `out-of-time` on 30 October. The ring-lost closing entry now reads well for a claim as well as a capture.
- 1,000 seeds: Rivendell 63.7%, Ring lost 36.1%, out of time 0.2%. About a third of the losses are the Nine at the Ford; most of the rest are the Witch-king's riders at Weathertop or on the Road either side. The canonical way, every stop and date of the calibrated journey with Rivendell on 20 October, comes up in about a quarter of seeds (76 of the first 300). 1,000 runs take about 2 s.
- Seams under test (chosen by me, no user to confirm): `ScenarioFile.Load` of the milestone file (`MilestoneCastTests`, data parts of the anchor tests); `Run.Start`/`Run.Complete` with Fate settling anchors to 0% or 100% (`Milestone.Play`, `PlayUntilRolled`; `BlackRidersInTheShireTests`, `StriderAtBreeTests`, `WeathertopTests`, `GlorfindelsRideTests`, `FordOfBruinenTests`, `CanonicalWayTests`); the CLI `run` command (`RoadToRivendellTests`, goldens); and the review list file (`AnchorReviewListTests`). Tests pinned to the old two-rider, end-at-Bree scenario were updated, and both golden runs regenerated from real runs.
- Open: a company that arrives somewhere part way through a day travels on the same day, so on the Road the hobbits leave Bree before Strider joins and he can't steer them into the marshes; the Old Forest way arrives at day's end, as calibrated. Hobbits who spot riders fall upon them like any other company (design §9), which reads oddly. A rider who takes the Ring may put it on in a second encounter the same day.
