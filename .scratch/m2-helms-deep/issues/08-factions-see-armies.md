# 08: Factions see armies

**What to build:** Armies are seen, so factions can act on beliefs about them (spec, "Beliefs about armies"; ADR-0002). The existing detection rule, at the scenario's reach, also finds hostile armies, with a large detection bonus against armies so that a host within reach is in practice always seen. The searcher can be a company or an army. A faction remembers each army it has seen: its last-known place, an estimate of its strength, and how old the sighting is. Sightings appear in the chronicle and in `--faction` views.

**Blocked by:** 01

**Status:** ready-for-agent

- [ ] A company or army within detection reach of a hostile army nearly always sights it, and the sighting faction's beliefs record the army's place, estimated strength and age.
- [ ] Armies search too: a hostile company within an army's reach can be sighted, through the existing contest against the company's weakest stealth.
- [ ] The army detection bonus is read from the `battles` section and validated.
- [ ] An army sighting that is news to the faction gets a chronicle entry known only to that faction. `run --faction` shows it to that faction and hides it from others.
- [ ] Milestone 1's sightings and golden runs are unchanged.
