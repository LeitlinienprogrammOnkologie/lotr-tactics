# 16: Tune and close milestone 2

**What to build:** Batch runs tune the Helm's Deep scenario until the Hornburg holding, the canonical outcome, is the most common but not certain. Then the milestone closes on its exit checks (spec, "Further notes"; design §15). The starting proposal is the Hornburg holding in 60–75% of runs, falling in 20–35%, and time running out in at most 15%, but the targets are agreed with the user first.

**Blocked by:** 12, 15

**Status:** ready-for-agent

- [ ] Target shares are agreed with the user before tuning.
- [ ] A batch report over two separate ranges of at least 1,000 seeds each meets the agreed targets, and a test checks them on both.
- [ ] Fate placements visibly move outcomes. A test shows, for example, that lowering the dawn arrival or the Huorns raises the share in which the Hornburg falls.
- [ ] The speed check passes: 1,000 Helm's Deep runs in under a minute.
- [ ] A tuning document records the final numbers, what was tried and the reasons, as milestone 1's did.
- [ ] Design §14 records the Helm's Deep slice, and §16 the battle starting values. An ADR records that battles are fought only at places.
- [ ] Every exit check is an automated test, and the whole suite passes, milestone 1's included.
