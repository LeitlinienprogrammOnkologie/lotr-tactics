# 10: Verdicts

**Part:** 5A

**What to build:** A scenario can decide its war by data, and the run plays on (spec, "Verdicts"; ADR-0003, amended; design §10).

**Blocked by:** 08

**Status:** ready-for-agent

- [ ] `verdicts` each have an id, a side, conditions from the preconditions' vocabulary and a template.
- [ ] They're checked after the sway phase and before the end conditions and the ending rule. The first in scenario order whose conditions hold is recorded once, as a turning point known to every faction.
- [ ] If the ending rule leaves one side standing before any verdict has been recorded, it records one for that side.
- [ ] The run plays on to its ending, and Fate can place while it does.
- [ ] The snapshot and the run carry the verdict, and `run` prints it.
- [ ] A scenario without verdicts plays as before.
- [ ] The invented test world gains verdicts. Its golden run is regenerated only if this changes it, and the change is reviewed.
- [ ] The Done section answers the Wheel of Time check in a line or two (ADR-0008, amended).
- [ ] The slices' golden runs, target shares and speed checks, and the browser's golden-run check, pass unchanged.
