# 04: Delays and news

**What to build:** The rest of the light effects (spec, "Effects"):

- `delay`: the subject loses `days` (0 to 1) of its next day's travel or march.
- `giveAway`: every faction of the other side gains a sighting of the company where it stands, as detection would give. The entry is also known to them.
- `learn`: the subject's factions gain a sighting of the nearest hostile company or army within `reach` travel days, if there is one. If there's no one, the effect is silent.

**Blocked by:** 01

**Status:** needs-triage

- [ ] A delayed company or army covers less ground the next day, by the set fraction, and then travels normally.
- [ ] After `giveAway`, the other side's factions believe the company is where it is, and hunters act on it. The entry is known to those factions.
- [ ] After `learn`, the subject's factions believe the nearest hostile company or army within reach is where it truly is. Beyond reach, nothing is learned and nothing is noted.
- [ ] Load errors name the field: `days` out of range, a negative `reach`, or `giveAway` on an army-only incident.
