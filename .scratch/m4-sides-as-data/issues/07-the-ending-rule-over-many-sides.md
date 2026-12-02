# 07: The ending rule over many sides

**What to build:** The ending rule counts any number of sides: each side that falls gets its last stand, the last side standing wins, and if every side falls it's a draw (spec, "The ending rule over many sides"; design §10; ADR-0003's amendment). Today `EndingRuleCheck` loops over `[Good, Evil]` and the other side wins. Verdicts and playing on past them come with milestone 5: here, winning still ends the run.

**Blocked by:** 02

**Status:** ready-for-agent

- [ ] Each side that has ever had an active character can fall. When it has none, its last stand opens, and anything that gives it an active character during the last stand revives it. A last stand that closes with the side still empty means the side has fallen.
- [ ] When only one side that can fall still stands, it wins, with its own `wins` template. When every such side has fallen in the same tick, or a last stand closes while every other side has fallen too, it's a draw.
- [ ] A side that has never had an active character can't fall. A side that gains its first one during a run can fall from then on.
- [ ] The stall rule is unchanged. The end conditions come first, then the last stands, then the stall rule.
- [ ] The scenario file's rule for when ending templates are needed covers any number of sides, and the error names the template.
- [ ] `Run.LastStandOf` takes a side id. The batch's endings tally counts `<side id>-wins`, `draw` and `undecided`.
- [ ] Three-side tests cover:
  - one side falling while two stand on
  - a revival during a last stand
  - the last side standing
  - two sides falling in one tick, leaving a winner
  - every side falling for a draw
- [ ] The golden runs, target shares and speed checks pass unchanged.
