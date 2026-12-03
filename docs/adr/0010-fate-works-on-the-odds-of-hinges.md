# Fate's points change the odds of hinges, and early points count for more

In a scenario of a whole war, Fate places only on **hinges**, the anchors where the story is really in doubt. One whole point doubles or halves a hinge's odds (the chance that it fires against the chance that it doesn't), with at most four points on one hinge, in either direction. Points that have stood for 30 days when the hinge rolls count one and a half times. Taking a placement back returns all of it on the day it was made, and afterwards half, rounded down, so a single point is lost. One fixed budget lasts the whole war, aftermath included. Every number here is scenario data, to be tuned.

Until now one point shifted any anchor by ten percentage points. Measured on the slices in December 2026, that had four faults:

- **Near-certain anchors were strong levers against the story and weak ones for it.** At 99%, a point against took ten percentage points and a point for could add one. In Helm's Deep a point moved the Hornburg holding by three or four percentage points for, and about seven against.
- **Long shots were the cheapest lever.** A point took a 2% anchor to 12%, six times its chance.
- **Some arcs had no lever.** On the road to Rivendell, spending 11.5 of 12 points well moved Frodo's arrival from 69.0% to 71.9% of runs, since riders falling upon the company settle most of its losses, not anchors.
- **Committing early was never worth it.** A placement could wait until the day before its anchor rolled, at the same price and with a full refund until then, so placing early only risked locking the points.

Odds can't reach certainty, so no hinge is ever safe, and they price a long shot as the gamble it is. Keeping Fate to hinges puts the points where the story turns, and keeps the panel short for a whole war. The early bonus, with a withdrawal that costs something, makes foresight against waiting a real choice.

## Considered Options

- **Ten percentage points a point, as before**: rejected for the faults above. The slices keep it, since they're frozen with their golden runs, so the price is scenario data and the engine knows both.
- **Every anchor can be placed on**: rejected. Most anchors only follow from an earlier decision, so a whole war's panel would be mostly levers for undoing what the war has already decided.
- **Fate also lends luck to a character's contests**: rejected. Points would no longer mean one thing. Where an arc is settled by encounters, as on the road to Rivendell, it gets hinges from the books at the points where it's won or lost.
- **Income during the war, or points earned by what anchors do**: rejected. Saving for the end or spending early is the most interesting choice Fate has, and income softens it.
- **Placements close some days before a hinge rolls**: rejected. It punishes waiting without rewarding foresight.
- **A full refund until the roll**: rejected. With the early bonus, placing everything on the first day and taking back what isn't needed would risk nothing.

## Consequences

- Fate can't stop what follows from a hinge, such as the Ents breaking Isengard once they've marched. It has to act on the hinge.
- A hinge can't start at 0% or 100%, since odds can't move those. That's a load error.
- A point against a hinge that is already likely still moves its chance about twice as much as a point for it. At 99% that is about one percentage point against half of one.
- Four points take a 2% hinge to 25%, or 57% if they stood early, so a long shot stays a gamble, and a full budget goes to at least three hinges.
- The target is reach, not balance on paper. Spending the whole budget well on the Ring's destruction brings it from 10–15% of runs to about 40%, and in each arc three points spent well move its main outcome by 10 to 20 percentage points, for or against. Batch tests check both, the first once every arc is written.
- Twelve points against the Ring's destruction can still end nearly every chance of it, because it starts low.
- The strength of a placement is worked out as a product (points, times the early bonus), so a character's **weight of fate** can join it when a scenario needs one ([ADR-0008](0008-whole-world-scenarios-for-any-setting.md), amended).
