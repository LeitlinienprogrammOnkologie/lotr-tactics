# 17: The ending rule, last stand and stall rule

**What to build:** The universal ending rule (design §10, ADR-0003), checked at the end of every tick. When one side has no active characters, a last stand opens. Any change that gives the fallen side an active character again revives it, and if the last stand closes with the side still empty, the other side wins. If both sides empty in the same tick, the run is a draw. If no character changes state for a long stretch, the run ends as undecided. Scenario end conditions add to this rule and never replace it.

**Blocked by:** 12

**Status:** ready-for-agent

- [ ] Only named characters on a side count. Neutrals and armies never do.
- [ ] The lengths of the last stand and the stall rule come from scenario data, with defaults of 90 and 365 days.
- [ ] Test scenarios cover a side wiped out and the other winning, revival during a last stand (a subdued character escaping), a draw, and a stall.
- [ ] The chronicle's closing entry names how the run ended.
