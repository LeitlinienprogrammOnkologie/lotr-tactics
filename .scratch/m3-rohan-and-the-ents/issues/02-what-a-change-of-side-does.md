# 02: What a change of side does

**What to build:** Everything that depends on side reads the faction's current side each day, so a change of side made at the end of a day takes effect everywhere the next day (spec, "What a change of side does"). Today some of it is fixed at the start or at load: the ending rule's record of which sides have stood, a corrupted character's side worked out as the opposite of their faction's, and load-time checks on army leaders and capture goals.

**Blocked by:** 01

**Status:** done

- [x] **Armies**: an army becomes hostile, or stops being hostile, to the other side's armies, through battles, detection and captures. A battle ends when one side has no army left at the place, through a change of side as through anything else, with the usual battle-ends entry.
- [x] **Capture goals**: a capture goal on a place the army's own side now owns counts as holding it.
- [x] **Companies**: members on opposite sides (good and evil) part ways, the newly opposed one leaving alone, as a corrupted character does. Neutrals may travel with either side.
- [x] **Captives**: a captive whose captors are no longer of the side opposed to them walks free, with the escape-style entry.
- [x] **Corrupted characters**: they're on the side they switched to, recorded when they were corrupted. A test shows the faction changing side afterwards doesn't change theirs, and that redemption returns them to their faction's current side.
- [x] **Ending rule**: it counts the new sides at once. A side that gains its first character during a run can fall from then on. A swayed faction can reopen a fallen side's last stand (design §10, ADR-0003).
- [x] **Leaders**: an army leader whose faction changes side relative to the army is handled the way the existing leader rules handle a switch of side.
- [x] Beliefs are kept as they are.
- [x] Each of these is tested through the run on a synthetic scenario, using the shift-a-disposition effect to change sides.
- [x] Milestones 1 and 2's golden runs, target shares and speed checks pass unchanged.
- [x] **Docs**: ADR-0002's amendment says sides are open to see, like owners. Design §5 records the corrupted character's recorded side, and §10 the side gaining its first character.

## Comments

**Done (agent):**

- Data shapes: no new JSON fields. What changed at load (`ScenarioFile.SideChanges.cs` holds the helpers):
  - `WhatPutsCharactersOnASide(characters, factions, movedBy)`: when no character starts on a side but the scenario can move a disposition (`WhatMovesADisposition` is not null) and a faction that isn't fixed has members, it returns where the scenario first moves one. Then the five encounter and state templates (`CheckEncounterTemplates`, run after `WithSideTemplates`, since `WithEncounterTemplates` still runs early), `killedInBattle` and `takenInBattle` (with armies), and the ending rule's `goodWins`, `evilWins` and `draw` (unless a date end condition comes first) are needed. The errors read "templates.encounterAtPlace is needed, because anchors[0].effects[0] can put characters on a side." and "endingRule.templates.goodWins is needed, because anchors[0].effects[0] can put characters on a side, and no date end condition ends its runs before a last stand of 2 days can close."
  - `SidesCanChange(faction, other, factions, movedBy)`: two different factions, not both fixed, in a scenario that can move a disposition. `CheckCaptureGoals` lets a capture goal on a place a faction of the striver's side owns at the start load when this holds. A goal on a place the striver's own faction owns still fails. `CheckArmyLeaders` lets the leader of an army an anchor adds start on another side when this holds. `ArmyLeaders.Joining` then gives the army no leader if they're still on another side when it joins. The leaders of the scenario's own armies are still checked exactly, since sides at the start are certain.
  - "Can move a disposition" is scenario-wide, an over-approximation: once anything can move any faction, every faction that isn't fixed counts as able to move.
- Where the code lives. There's one rule: every side is read as it is now.
  - `FactionDispositions.SideOf(faction)` and `SideOf(army)`.
  - `PlaceOwners.SideOf(place)` gives the owner's side now. `PlaceOwners` now takes the `FactionDispositions`, and `Pass(OwnerTest)` reads current sides (`OwnerTest.IsMetBy(owner, sideOf)`).
  - `CharacterStates(scenario, sides)`: `SideOf(character)` is the faction's side now, the own disposition's for a factionless character, or the recorded side once corrupted. `Standing.Switched` became `Side? SwitchedTo`, set to `Opposite()` of the side the character is on when corrupted. It's kept while they're subdued, give up, are killed or are freed as corrupted, and cleared only on becoming active. `FactionOf` for a corrupted character is the first faction, in scenario order, on the switched-to side now.
  - `DecisionContext.SideOf(faction)`, set from `TickContext.Decisions`, is used by `ArmyDecisions` for hostility and for the shelter of its own side's places.
  - `Battles` (`OneTick`, `EndOver`, `Round`, `Break`, `RetreatRoute`, `AreAtBattle`, `ProtectionOf`), `Captures.OneTick`, `BattleRisk`, `ArmyDetection.OneTick`, `ArmyLeaders` (every method takes `FactionDispositions sides` in place of `Scenario`) and `Wearing.SignalCostOf` all read current sides.
  - `Scenario.SideOf(Army)` is gone. `Faction.Side` and `Scenario.SideOf(character)` are the starting sides now, for load-time checks and the run's start only.
- New rules:
  - Companions part ways in `Run.PartOpposedCompanions` (`Run.ChangesOfSide.cs`). Each active member of a faction that changed side this tick (`_dispositions.Changes` with `Tick == Tick`), who travels with someone acting for the opposed side, leaves alone through `CompanyChanges.Leave`, with no entry of its own. Companies go in the order they stand and members in theirs, so when both companions' factions changed, the first one leaves. Corrupted members don't leave for a change of side, and neither do neutrals.
  - Captives walk free in `Captivity`. Captors are the holding company's acting members on the side opposed to the captive's, and the escape contest uses their best perception. With none left, the captive walks free without a contest. An army holds a captive only while it guards them and is on the opposed side. The entry is the usual `escape`.
  - `CapturePlaceGoal` already scores like reaching a place, and `Captures` never takes a place its own side owns, so "counts as holding it" needed no new code, only the load change above and a test.
  - The ending rule needed no code. `EndingRuleCheck` already updates `_hasStood` each tick, and now reads current sides through `CharacterStates`.
- Tick order: the side reads take effect wherever they happen. `PartOpposedCompanions` is the last step of the day, after the sway phase (`SettleSway`) and before the end conditions, so it catches every change of the day, whether from an anchor or the sway phase.
  - A change from an anchor ends the battle that day (`_battles.EndOver` runs after the anchor roll). It also takes a leader from an army, and lets an army take a place, that day.
  - A change from the sway phase does all of that the next day. That day's `Battles.OneTick` ends the battle with the usual entry, and `SettleLeaderless` and `SettleCaptures` follow.
  - Either way, companions part that day, captives walk free in the next day's escape phase, and battles, sightings and encounters start the next day.
- Seams under test (the run, on `SideChangeScenario`, a `LeaderScenario.JsonWithPeople` scenario whose west, east and hillfolk aren't fixed, with side, restored, armyAppears and ending templates, a 2-day last stand, and the hillfolk's disposition settable): `tests/LotrTactics.Tests/Sway/`
  - `SideChangeArmyTests`: a battle ends; a neutral army sights and fights once its faction joins a side, and its faction keeps its beliefs after falling back; captures both ways; a capture goal counts as holding; leaders.
  - `SideChangeCharacterTests`: the recorded corrupted side and redemption; parting; neutrals travelling with either side; captives held by a company and by an army.
  - `SideChangeEndingTests`: the first character gained, a revived last stand, a side falling once its faction goes neutral.
  - `SideChangeFileTests`: encounter and ending templates, capture goals, anchor-added leaders.
- Suite: 1,341 passed and 6 skipped (missing ME-GIS layers), 1,347 in all, 27 new. The golden runs, target shares and speed checks are unchanged. After merging tickets 04, 06, 07 and 08: 1,439 passed and 6 skipped, 1,445 in all, with 1 more test, `CompanionsPartWaysTheDayTheSwayPhaseChangesASide`, through harm to a place cared about.
- Docs:
  - Design §5 has a new bullet list of what a change of side does, and the corrupted character's recorded side.
  - §7 says sides are open to see. §9 says captives walk free once no captor is opposed. §10 covers a side gaining its first character, a revived last stand, and a side lost to neutral.
  - ADR-0002's amendment gains "Sides are open to see too".
  - The glossary sharpens **Corrupted** and **Side**.
- Merged with tickets 04, 06, 07 and 08:
  - The conflicts were in `ScenarioFile.cs`, `DecisionContext`, `TickContext`, design §7 and ADR-0002, all resolved keeping both sides. `WhatMovesADisposition` now takes `characters`, so the load-time template needs and the relaxed checks above now also count leaders, sway goals and cares.
  - The sway phase runs after the successions, not before the anchor roll as ticket 01 suggested. So `PartOpposedCompanions` moved after it.
  - New side reads go through `FactionDispositions` or `CharacterStates.SideOf`, never `Faction.Side`.
  - Behaviour change for ticket 04: a leader's side is read as it is now. So a leader of a neutral faction pulls nowhere until the faction joins a side, and from then on pulls it further onto that side each day. Fangorn, once roused, is pulled further toward good by Treebeard every day, which matters for ticket 14's tuning.
  - Behaviour change for ticket 08: `FactionLinesTests` expected the roused woods to stay at 64, which relied on the warden's starting (neutral) side. Their warden now pulls them to 94 by the deadline, and the two expectations say so.
- For ticket 05: a dominated character is subdued, and `Captivity` now frees any captive whose company holds no acting member opposed to them. The dominator is on the other side by load rule, so domination survives that only while the sides stay opposed. Domination ends by its own rule ("makes no escape contest"), so exclude dominated characters from `Captivity`'s contest and walk-free paths.
- For ticket 10: the Ents' army can be led by Treebeard without a load error, since they're the same faction. A Fangorn army with a capture goal on Isengard loads either way.
- Left open:
  - A character an anchor puts into a company of the opposed side (`joinCompany`) isn't parted, as before for corrupted characters.
  - A disposition shifted mid-day, by an anchor that needs someone at a place, is read at once by everything later that day. Companions part only at the end of the day.
  - A neutral character who is corrupted switches to neutral (`Opposite()` of neutral), as before.
