# 05: Calibrate travel days to Appendix B

**What to build:** Travel days on the milestone map's routes are set so that, with no hunters or anchors in play, hobbits taking the canonical way arrive when Appendix B says they did. GIS lengths are used only to split a known journey between its routes (design §5), because ME-GIS isn't drawn to Tolkien's scale.

**Blocked by:** 04

**Status:** done

- [x] The calibration targets are recorded with their Appendix B dates: leaving Hobbiton on 23 September, Bree on 29 September, Weathertop on 6 October and the Ford of Bruinen on 20 October 3018, plus the other dated stops along the way.
- [x] A test runs the canonical route with no hunters and checks each arrival date to within one day.
- [x] Routes off the canonical path get travel days at the same pace for their terrain, so alternative routes are plausible.

## Comments

**Done (agent):**

- Targets: the import recipe `data/maps/road-to-rivendell.import.json` gained `"calibration": { calendar, journey: [ { place, date?, event? } ] }`. The journey is Hobbiton (23 Sep) > Woodhall (24 Sep) > Bucklebury Ferry > Crickhollow (25 Sep) > Old Forest (26 Sep) > Barrow-downs (28 Sep) > Bree (29 Sep) > Midgewater Marshes > Weathertop (6 Oct) > Last Bridge (13 Oct) > Trollshaws > Ford of Bruinen (20 Oct) > Rivendell. Woodhall and Crickhollow are dated by the story of Book I, not Appendix B, and say so; each `event` is in our own words.
- Rule (in the tool, `tools/LotrTactics.MapImport/Calibration.cs`): travellers set out at the start of the first date and arrive at each later dated stop by the end of its date, so they spend that night there (the Weathertop attack, the Ford). A leg's days are split over its routes by their layer lengths, to 0.1 day with a running total so the leg adds up exactly. Rests such as the day with Bombadil are folded into the travel days. Each terrain's pace is the dated journey's km on it over its days there; every other route, and Rivendell after the last date, goes at that pace. `kmPerDay` is now optional and only paces terrains the dated journey doesn't cross (naming a calibrated terrain is an error); the milestone recipe has none.
- Map re-imported: road 14.5 km a day, lane 15.5, fields 22.9, forest 13.2, downs 24.7, marsh 12.0, hills 14.4 (ME-GIS km). The Great Road from Hobbiton to Bree now takes 5.6 days, so the golden run (Frodo's only goal is Bree) reaches Bree on 28 September instead of 27; the golden file and the Strider test's date are updated. Rivendell is reached 1.4 days after the Ford (22 October) unless an anchor moves the company.
- Seams under test: the tool's `Program.Run` on the fixture world (`CalibrationTests`: leg split, end-of-day convention, paces, `kmPerDay` fallback, ten refused calibrations); the committed recipe and map through `Run` (`CanonicalJourneyTests`: the dates, and the four hobbits on a map cut down to the journey, with no factions or anchors, arrive within a day of every date, in fact on it); with the layers, every off-journey route is within 0.1 day of its terrain's pace and every terrain is paced by the journey; and the existing re-import and golden-run tests.