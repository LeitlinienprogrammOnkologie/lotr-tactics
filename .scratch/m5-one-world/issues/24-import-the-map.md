# 24: Import the map

**Part:** 5C

**What to build:** `data/maps/war-of-the-ring.json` is imported from ME-GIS by a committed recipe and calibrated to Appendix B (spec, "The map"; design §5).

**Blocked by:** 12, 20

**Status:** ready-for-agent

- [ ] The map has the reviewed places, regions and edge places. Its test imports it again from the layers and compares, and skips without them.
- [ ] The dated journeys arrive on their dates: the slices' journeys, the Fellowship's to Amon Hen, Frodo and Sam's to Mount Doom, the Grey Company's, and the ride to Minas Tirith. Any that mislead the calibration are recorded as uncalibrated, with the reason.
- [ ] Every place can be reached from every other, edge places included.
- [ ] Every place has a description, in our own words.
- [ ] No committed file holds a coordinate.
