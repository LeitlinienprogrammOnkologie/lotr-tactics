# 02: Hostile armies fight a battle

**What to build:** Armies of opposite sides at the same place fight one round a day (spec, "Battles"; design §9). Each round, each side's casualties come from the other side's strength scaled by morale, times a casualty rate, with seeded noise. Losses reduce strength and cost morale in proportion to the share lost. An army brought to zero strength is destroyed. The chronicle gets an entry when a battle begins and one when it ends, giving its length in days and both sides' losses, known to every faction with an army at the place. The battle values live in a new `battles` section of the scenario data.

**Blocked by:** 01

**Status:** ready-for-agent

- [ ] Two hostile armies at one place fight a round each tick until one side has no army there. Armies of the same side, or where one is neutral, don't fight.
- [ ] A much stronger army destroys a much weaker one over a range of seeds, and both lose strength and morale.
- [ ] The casualty rate, the noise and the morale lost per share of strength lost are read from the scenario's `battles` section. Bad values fail to load, naming the field.
- [ ] The chronicle has a battle-begins entry and a battle-ends entry with the length in days and each side's losses. They are known to the factions with armies there and use the scenario's templates.
- [ ] All draws go through the keyed random source with stable keys for armies, and the same seed gives the same battle.
- [ ] A scenario with no armies plays exactly as before.
