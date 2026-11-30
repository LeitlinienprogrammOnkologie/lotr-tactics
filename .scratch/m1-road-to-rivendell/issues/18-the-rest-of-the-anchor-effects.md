# 18: The rest of the anchor effects

**What to build:** The anchor effects this milestone still lacks (design §4): changing a character's state, transferring or destroying an item, rewriting goals, adjusting a pool, and planting a belief, true or false. Shifting a disposition and adding or removing an army wait for milestone 2, along with swaying and armies.

**Blocked by:** 06, 14

**Status:** done

- [x] Each effect works from scenario data and has a test.
- [x] Planting a false belief makes the target faction act on it, for example by sending hunters the wrong way.
- [x] An effect that can no longer apply, such as harming a character who's already dead, is skipped and noted in the chronicle. It doesn't cause an error.

## Comments

**Done (agent):**

- Data (shape in `src/LotrTactics.Core/Scenarios/ScenarioFile.AnchorEffects.cs`): `changeState { character, state: active|corrupted|subdued|gaveUp|killed, byCompanyOf (only and always for subdued/killed), forGood? (gaveUp/killed) }`, `transferItem { item, to, from?, byForce? }`, `destroyItem { item, holder?, byForce? }`, `adjustPool { character, pool: will|hope, by != 0 }`, `rewriteGoals { character, goals: [...] }` (goals as on a character, may be empty), `plantBelief { faction, characters, place? }` or `{ faction, item, holder? }` (left out = the truth as it stands). New templates: `effectSkipped` (`{date} {anchor} {subject}`, needed once any anchor has an effect, so the milestone scenario has one), `gaveUp` and `restored` (`{date} {character}`). An anchor that subdues needs `subdued` and `escape`, kills `killed`, corrupts or lowers a will `corrupted`.
- Core: records `ChangeState`, `TransferItem`, `DestroyItem`, `AdjustPool`, `RewriteGoals`, `PlantPositionBelief`, `PlantHolderBelief`, `SkippedEffect(Tick, Anchor, Effect, Subject)`, `ItemDestruction`; `Run.SkippedEffects`, `Run.GoalsOf`, `Run.IsDestroyed`, `Run.ItemDestructions`; `FactionBeliefs.LearnPosition`; internal `CharacterGoals` (decisions read goals through `DecisionContext.GoalsOf`). `AnchorEngine.Roll` now returns each firing with its outcomes, which `Run` writes after the anchor's entry.
- Rules: state changes go through `CharacterStates.Change`; captors or killers take items (`ItemHolders.TakeFrom`); freeing a subdued character is an escape from their holders. Transfers use `HandOver` (a claim refuses) or `Take` with `byForce`. A destroyed item is held by no one: no drain, lure, claim, transfer or `heldBy`. After each firing, `ItemEffects.SettleWills` runs, so a will an anchor spends fails that day and a low-will receiver claims at once.
- Skips: an effect on a killed character, a refused or impossible transfer, a destroyed item, captors who no longer act, a change the states table forbids, or the true position of a killed character is skipped, recorded in `Run.SkippedEffects` and noted with `effectSkipped`. It never throws. Design §4 says so.
- Knowledge: an anchor is known to the factions of the characters it names and of the factions it plants beliefs in (not the factions of a belief's subjects); a planted belief has no entry of its own.
- Merge with 15 and 16: a destroyed item lures no one, and "keeping faith" weighs the goals a character has now. Golden runs unchanged.
- Seams under test: `ScenarioFile.Load` (`AnchorEffectDataTests`), `Run` on `EffectScenario`/`HuntScenario`/`ItemHuntScenario`/travel map (`AnchorStateEffectTests`, `AnchorItemEffectTests`, `AnchorPoolEffectTests`, `AnchorGoalEffectTests`, `AnchorBeliefEffectTests`). The false-belief test sends hunters to Northmoor while their quarry waits at Eastmoor.
- Open: an item's destruction teaches no faction that it is gone, so item hunts go on; disposition and army effects wait for milestone 2.