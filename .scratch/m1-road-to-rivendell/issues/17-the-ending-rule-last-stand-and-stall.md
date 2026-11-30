# 17: The ending rule, last stand and stall rule

**What to build:** The universal ending rule (design §10, ADR-0003), checked at the end of every tick. When one side has no active characters, a last stand opens. Any change that gives the fallen side an active character again revives it, and if the last stand closes with the side still empty, the other side wins. If both sides empty in the same tick, the run is a draw. If no character changes state for a long stretch, the run ends as undecided. Scenario end conditions add to this rule and never replace it.

**Blocked by:** 12

**Status:** done

- [x] Only named characters on a side count. Neutrals and armies never do.
- [x] The lengths of the last stand and the stall rule come from scenario data, with defaults of 90 and 365 days.
- [x] Test scenarios cover a side wiped out and the other winning, revival during a last stand (a subdued character escaping), a draw, and a stall.
- [x] The chronicle's closing entry names how the run ended.

## Comments

**Done (agent):**

- Data: an optional `"endingRule": { "lastStandDays": 90, "stallDays": 365, "templates": { "goodWins", "evilWins", "draw", "undecided" } }` (`ScenarioFile.EndingRule.cs`), each template with `{date}` only. Last stand 0 or more (0 closes it the day the side falls), stall 1 or more. `Scenario.EndingRule` is an `EndingRule(LastStandDays, StallDays)` with `Templates`.
- A template is needed only if runs can reach it: the side templates once a character is on a side, and `undecided` always, unless a date end condition ends every run by the day the rule could first fire (tick `lastStandDays` or `stallDays`). So scenarios ending on 30 October 3018 (tick 37), the milestone one included, need none of them with the default lengths, and no existing scenario had to change. `endConditions` is now optional, since the rule ends every run.
- How a run ends: `Run.EndedBy` stays a string. The rule's endings are `good-wins`, `evil-wins`, `draw` and `undecided` (`EndingRule.Endings`); no end condition may take those ids. Batch reports list them after the end conditions, as ticket 08 built, and the closing entry is known to every faction. `Run.LastStandOf(side)` gives the tick a side's open last stand began.
- Rule as built (`Runs/EndingRuleCheck.cs`, called from `Run.Step` after the end conditions): a side counts its characters whose state is active and whose `SideOf` is that side. A side falls on the first tick it has none, after having had one, so a side nobody starts on never falls. Any later tick with an active character revives it. A last stand closes `lastStandDays` after the fall: the other side wins if it has an active character, otherwise it's a draw. The stall rule ends the run `stallDays` after the last change of state, or after the start. Order each tick: end conditions, last stands, stall.
- Seams under test: `ScenarioFile.Load` (`Endings/EndingRuleFileTests`), `Run` on `EndingScenario` (`EndingRuleTests`, `StallRuleTests`) and `Batch.Complete` (`EndingBatchTests`). Design §10 now records the draw and ordering decisions. Not done: the stall rule's "summary of where things stand" (only the closing entry exists).
