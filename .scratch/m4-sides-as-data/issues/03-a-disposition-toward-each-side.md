# 03: A disposition toward each side

**What to build:** A faction, or a character outside a faction, holds a disposition toward each declared side, and its side follows them (spec, "Dispositions toward each side"; design §5). A move toward a side raises the disposition toward it and lowers it by the same amount toward every side hostile to it. With two sides hostile to each other this is exactly today's single disposition. This ticket lifts ticket 02's two-side limit for everything about dispositions.

**Blocked by:** 02

**Status:** ready-for-agent

- [ ] `dispositions` maps side ids to −100…+100, with missing sides at 0. A single `disposition` number loads only with exactly two hostile sides: toward the first side it's that number, toward the second its negative. Anything else is a load error naming the field.
- [ ] Joining: a faction on no side joins the side it favours most among those at +60 or more, with ties going to the side declared first. A faction on a side moves to another only when its disposition toward that one reaches +60 and is higher than toward its own. It falls back to neutral when its disposition toward its own side comes inside +30. Starting sides follow the same rule.
- [ ] Moving: a move toward a side raises its disposition and lowers each side hostile to it by the same amount, and a move away does the reverse, each clamped to −100…+100. Fixed factions never move.
- [ ] Harm moves a faction away from the harming side, a won envoy contest toward the envoy's side, and the pull toward the side the leader pulls to, each through the one move rule.
- [ ] The anchor effect `shiftDisposition` takes `toward` or `awayFrom` a side and a positive `by`. The fixtures' signed `by` is rewritten to match. `onSide` takes any declared side or `neutral`.
- [ ] A property test over many random sequences of moves shows that a two-side scenario's per-side dispositions and side match the old single-number rules exactly.
- [ ] Three-side tests, on a helper with two allied sides and one hostile to both, cover: the thresholds, ties, coupling (harm by one ally moves a faction toward the third side and leaves its disposition toward the other ally alone), a fixed faction, and a pull that crosses sides.
- [ ] The run exposes each faction's disposition toward each side. Callers that read one number (the snapshot, the CLI's closing lines, the sides tally) keep today's output for two-side scenarios, and tickets 08 and 10 extend them.
- [ ] The golden runs, target shares and speed checks pass unchanged.
