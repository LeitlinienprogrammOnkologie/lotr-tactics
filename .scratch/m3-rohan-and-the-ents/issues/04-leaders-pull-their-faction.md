# 04: Leaders pull their faction

**What to build:** Each day a faction's leader pulls its disposition toward the side they're in play for, by a scenario rate, `sway.leaderPull` in a new `sway` section (spec, "Faction leaders"). An active leader pulls toward their own side. A corrupted leader pulls toward the side they switched to. A captured leader, a leader who gave up, a neutral leader and a faction with no leader pull nowhere. Fixed factions never move. The pull stops at ±100, and the side follows ticket 01's thresholds. The dominated leader's pull comes with domination in ticket 05.

**Blocked by:** 01, 03

**Status:** done

- [x] A scenario's `sway` section loads, with `leaderPull` as a number of disposition points a day, 0 or more. A default is used when it's absent.
- [x] Each kind of pull is tested through the run:
  - an active good leader brings a drifted faction back
  - a corrupted leader drags their faction toward the side they switched to, until it changes side
  - captured, given-up and neutral leaders, a faction with no leader and a fixed faction don't move
- [x] The pull happens at a fixed point at the end of the day, before the side is read for anchor preconditions and the ending rule. Design §5 says where.
- [x] A scenario with no leaders plays exactly as before, and milestones 1 and 2's goldens are unchanged.
- [x] The glossary defines **pull**. Design §5 describes the pull, and §16 its starting value.

## Comments

**Done (agent):**

- Data shape (doc comment in `ScenarioFile.Sway.cs`): a new optional section `"sway": { "leaderPull": 5 }`. `leaderPull` is a whole number of disposition points a day, 0 or more, and 5 when it's left out or the section is absent. The record is `SwayRules` (`Scenarios/SwayRules.cs`, `SwayRules.Default`), on `Scenario.Sway`, read by `ScenarioFile.Sway(SwayData?)`. The file's record is `SwayData(int? LeaderPull = null)`, and `ScenarioData` now ends `..., BattlesData? Battles, SwayData? Sway`. Tickets 06 and 07 add `envoyShift` and `harmShift` to `SwayData`, `SwayRules`, the reader and the doc comment.
- Load errors: "sway.leaderPull must be 0 or more, but is -1.", a non-integer or non-number (System.Text.Json's error naming `$.sway.leaderPull`), and an unknown key in the section.
- What moves a disposition: `WhatMovesADisposition` now also names `factions[i].leader` for the leader of a faction that isn't fixed, after the anchors' shifts, so the three side templates become needed ("templates.joinsGood is needed, because of factions[2].leader."). That holds whatever `leaderPull` is, even 0, as the sway-phase decision words it. A leader of a fixed faction needs nothing.
- Rule: `FactionLeaders.PullsToward(faction, states)` gives a `Side`. A leader who acts (`CharacterStates.Acts`: active or corrupted) pulls toward `CharacterStates.SideOf(leader)`. Anyone else, and a faction with no leader, gives neutral, which means nowhere. `Run.PullByLeaders()` turns good into `+leaderPull` and evil into `-leaderPull`, and moves each faction in scenario order through `FactionDispositions.Shift`, writing each returned `SideChange` with `Run.Write(SideChange)`. `Shift` does the clamping at ±100 and leaves a fixed faction alone. Nothing is drawn, and the pull has no chronicle entry of its own: only a change of side it brings does, known to every faction.
- **Where the leader's side comes from (ticket 02):** for active and corrupted leaders alike it's `CharacterStates.SideOf`. Today that's the faction's starting side for an active leader, and its opposite for a corrupted one. Ticket 02 changes where it comes from: an active member's side becomes their faction's current side, and a corrupted character's the side recorded when they were corrupted. The pull follows with no change here. Two consequences once 02 lands:
  - An active leader of a faction that has fallen back to neutral pulls nowhere. So a faction that came inside ±30 under a corrupted or dominated leader doesn't come back through its freed leader alone. "A drifted faction comes back" means one whose disposition drifted while it stayed on its side.
  - Once a neutral faction joins a side, its active leader pulls it further onto that side: Treebeard holds Fangorn on the good side once it's won.
  - Until 02 lands, an active leader of a faction that has changed side pulls toward the faction's starting side. The tests avoid that case, so they hold either way.
  - Ticket 08's `Cli/FactionLinesTests` don't avoid it. In two of them, the woods are roused from +40 to +64 on 25 September while the warden leads them, and the expected line is "The woods: disposition 64, good side". Once 02 lands, the warden is on the good side from that evening and pulls +5 a day, so the woods end at 94. Whoever merges 02 with this should update those two expectations, or give that test scenario `"sway": { "leaderPull": 0 }` if the lines are all it means to test.
- Tick order: `SettleSway()` in the new `Runs/Run.Sway.cs`, called in `SimulateTick` right after `SettleSuccessions()` and before the end conditions, as the sway-phase decision says. So a leader who took over that day pulls that evening, and a change of side takes effect from the next day (anchors' `onSide` sees it at the next roll, tested). Its one step so far is `PullByLeaders()`. Tickets 07 and 06 put their steps before it, so the order is harm, envoys, pull.
- **For ticket 05:** add the dominated case to `FactionLeaders.PullsToward`, before the `Acts` check, since a dominated leader is subdued: pull toward the dominator's side (`states.SideOf(dominator)`). A captured leader stays at nowhere, and the test of that is the "a captured leader" case in `LeaderPullTests.PullingNowhere`. The glossary's **Pull** and design §5 already name the dominated case.
- For tickets 10, 11 and 14: the default of 5 a day keeps Rohan (+80) on the good side even if Théoden stays dominated through the whole slice. That's 8 pulls from 30 February to 7 March, to +40, still at +30 or above. Fangorn's leader pulls nowhere while Fangorn is neutral. Tune `sway.leaderPull` in ticket 14.
- For tickets 08 and 12: nothing new in the run's API. The pull's changes of side are in `Run.SideChanges` and the chronicle, with the kinds `joinsGood`, `joinsEvil` and `fallsBackToNeutral`.
- Seams under test: loading JSON and `Run.Start`/`SimulateTick`/`Run.Complete`.
  - `Sway/LeaderPullTests` (11): an active good leader brings a drifted faction back; a corrupted leader drags their faction to neutral and then to evil, with entries known to every faction; captured, given-up and neutral leaders, no leader and a fixed faction under a corrupted leader don't move; a pull of 0 moves nobody; the pull stops at ±100; a leader who took over that day pulls that evening (on `SuccessionScenario`); a change of side the pull brings is seen by an `onSide` anchor the next day.
  - `Sway/LeaderPullFileTests` (11): the section loads, its default, bad values, and the templates a leader makes needed.
  - Helpers: `SwayScenario.Led(json, factions...)` makes each faction's one member (`MemberOf`) its leader and adds the succession template, `SwayScenario.WithSway(json, "\"leaderPull\": 5")` adds the section, and `ChangeState` and `Capture` are anchor effects. `SuccessionScenario` now has `SwayScenario.SideTemplates`, since its leaders lead factions that aren't fixed.
  - The golden runs, target shares and speed checks are unchanged. The whole suite passes: 1,336, with 6 skipped for missing map layers (1,342 in all, 22 new). After merging ticket 08: 1,353 passed, 6 skipped, 1,359 in all.
- **Merged with ticket 08:** no textual conflicts. Ticket 08's `FactionLinesTests`, `BatchSidesLinesTests` and `BatchSidesTallyTests` added `SwayScenario.SideTemplates` to `SuccessionScenario.Json()` themselves. That scenario now has them, so I took out those additions, which had become duplicate JSON keys.
- Docs: the glossary defines **Pull**, and **Leader** says the leader drives the disposition through it. Design §5 describes the pull, its kinds and where it sits in the day. §16 gives its starting value, 5 a day in `sway.leaderPull`.
- Open: a scenario whose `leaderPull` is 0 still needs the side templates when a faction that isn't fixed has a leader. That keeps to the sway-phase decision's wording, and could be relaxed if an author ever needs it.
