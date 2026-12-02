# 06: Write the incidents for both maps

**What to build:** The content (spec, "Content"). `data/incidents/road-to-rivendell.json` and `data/incidents/westfold.json` give every place at least three place incidents, plus about 15 common incidents across terrains, sides and subjects. They're non-canonical colour in keeping with each place, written in our own words, never quoting the books and never repeating an anchor. `docs/incidents.md` lists them for the user's review, each with its effect and weight, as `docs/m1-anchors.md` does.

**Blocked by:** 02, 03, 04

**Status:** needs-triage

- [x] All 17 places on the road to Rivendell and all 9 in the Westfold have at least three place incidents, and a test checks it.
- [x] The Westfold's incidents include ones armies can meet, so Helm's Deep gets incidents too.
- [x] Every incident loads, and every template fills its slots.
- [ ] `docs/incidents.md` is written and the user has reviewed it.

## Comments

- 2026-12-01: The user asked agents to run through the user gates and leave them for review at the end: draft and re-pin as needed, but leave the "user has reviewed/approved" criteria unchecked. Target shares may not be changed without the user.
- 2026-12-01: Drafted (branch `re-06`). 98 incidents: the road to Rivendell has 52 place incidents (three per place, four at Bree) and 9 common ones; the Westfold has 30 place incidents (four at the Hornburg, the Fords of Isen and Isengard) and 7 common ones, mostly for armies. `docs/incidents.md` lists them; the user's review is still to come. What ticket 07 must know:
  - **Three per place is a content test, not a load error.** `IncidentContentTests` loads each milestone scenario with an incidents section naming its map's file (whether or not the scenario has one yet) and checks that every place has at least three place incidents that some company or army of that scenario could meet. A loader check would force every synthetic test scenario to give every place on the test map three incidents. The same class renders every template and runs 20 seeds of each scenario with a daily chance of 1. `IncidentReviewListTests` keeps `docs/incidents.md` in step with the files.
  - **Every incident says its `subject`.** The road to Rivendell's are all for companies. Delays and news in the Westfold are often for "either".
  - **The scenarios aren't touched.** Ticket 07 adds `"incidents": { "file": "../incidents/<map>.json", "dailyChance": 0.15, "cooldown": 5 }`; the files expect a cooldown of 5.
  - **Watch in tuning:** Strider (Bree) and Glorfindel (Rivendell) stand still from the first day, so they tend to spend those places' incidents before the hobbits arrive, including the Bree giveAway (weight 0.5). Hope changes are only colour on the road to Rivendell, since nothing reads hope there; will goes down only in `bad-dreams` (−3, one member).
