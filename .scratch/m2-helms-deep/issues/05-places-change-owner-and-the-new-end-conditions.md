# 05: Places change owner, and the new end conditions

**What to build:** A battle can win a place. At the end of a tick, a place whose owner's side has no army there, and where an army of the other side stands, passes to that army's faction. A place with no owner goes to the first army of either side to hold it alone. Two new end conditions let a scenario end on this: a place owned by a faction or side, and all of a faction's armies broken (spec, "Battles" and "End conditions").

**Blocked by:** 03

**Status:** done

- [x] A place changes owner at the end of the tick in which only the other side's armies are there. The chronicle has an entry known to the old and new owners.
- [x] A place with no owner goes to the first army of either side to hold it alone.
- [x] A "place owned by" end condition, naming a place and a faction or a side, ends the run when it holds.
- [x] An "armies broken" end condition, naming a faction, ends the run once that faction has fielded armies and none remain, whether they routed or were destroyed.
- [x] End conditions are checked before last stands and the stall rule, as now. Armies never count towards the ending rule, and a test shows a side with armies but no active characters still falls.
- [x] Bad end-condition data fails to load, naming the field.

## Comments

**Done (agent):**

- Rule (`Runs/Captures.cs`, `Captures.OneTick`; run side in `Runs/Run.Captures.cs`): at the end of the tick, **after the end-of-day anchors and before the end conditions**, places in map order: a place whose owner's side has no army there and where an army of the other side stands passes to the first such army's faction (run order); an unowned place passes to the first good- or evil-side army when only one side has armies there. Neutral armies take nothing, and a place a neutral faction owns is taken by no one. Armies on routes take nothing. Nothing is drawn. `PlaceOwners.Change` is the one way an owner changes, so ticket 04's garrison side and ticket 03's retreat preference follow captures automatically.
- Template `placeCaptured` (`{date} {place} {faction} {army}`; `{faction}` is the new owner), required when the scenario has armies or an anchor adds one (`ScenarioFile.Captures.cs`). New slot `ChronicleSlots.Faction`. Known to the old and new owners (only the new one for an unowned place).
- **Public API for tickets 11, 12, 09:** `Run.Captures` (`Capture(Place, From?, To, Army, Tick)`, in order) and `Run.BrokenArmies` (`BrokenArmy(Army, Faction, Place, How, Tick)` with `Broken.Retreated | Routed | Destroyed`, recorded from the battle events in `Run.FightBattles` via `NoteBroken`). An army removed by an anchor is **not** in `BrokenArmies`. Ticket 12 can tally both straight off finished runs. Ticket 11's owner precondition can read `_owners` (`Run.OwnerOf`); since captures run after the anchors, an anchor waiting on an owner rolls the day after the capture.
- End conditions (`Scenarios/ArmyEndConditions.cs`, parsed in `ScenarioFile.ArmyEndConditions.cs`): `{ "kind": "ownedBy", "id", "place", "faction" | "side", "template" }` (`{date} {place} {faction}`, owner's name; side is `good`/`evil`/`neutral`, the owner's side now) and `{ "kind": "armiesBroken", "id", "faction", "template" }` (`{date} {faction}`). `armiesBroken` holds once the faction has had an army in the run (`Run._fielded`: scenario armies, plus anchor-added ones noted in `Write(AnchorFiring)`) and none of its armies remain in `Run.Armies` (routed, destroyed or removed by an anchor; a retreated army remains). Both closing entries are known to every faction. Load errors: unknown place/faction, neither or both of faction and side, bad side, an `ownedBy` that already holds at the start ("so every run would end on its first day"), an `armiesBroken` faction that fields no army, bad template slots.
- The ending rule is untouched: `ArmyEndConditionTests.ASideWithArmiesButNoActiveCharacterStillFalls` shows a run ends the same way, on the same tick, with or without a strong army for the losing side.
- **Merge note for ticket 06 (and 07):** every army scenario now captures the unowned places its armies stand at, so exact-chronicle tests gain `... take {place} for {faction}.` lines at the end of the tick (I updated 17 such tests in `ArmyMarchTests`, `BattleTests`, `RetreatAndRoutTests`, `ArmyAnchorEffectTests` and `ArmySightingTests`, and, merging ticket 06, one in `ArmyLeaderTests`). Tests written in parallel will need the same. Since merging ticket 06, captures are settled right after `SettleLeaderless()`. `ArmyScenario` carries the `placeCaptured` template.
- Docs: glossary **Capture**; design §9 (captures) and §10 (the new end conditions).
- Seams under test: loading JSON and `Run.Start`/`SimulateTick`/`Run.Complete` (`Battles/CaptureTests`, `Endings/ArmyEndConditionTests`, `Endings/ArmyEndConditionFileTests`). The golden runs, target shares and speed check are unchanged; the whole suite passes (936 after merging ticket 06, 4 skipped for missing map layers).
