# 14: The Ring drains its holder, and a claim corrupts

**What to build:** Characters gain the will and hope pools (design §5). Items get effects defined in data, starting with two. Drain lowers the holder's will each day. Claim means a holder whose will reaches zero claims the item, becomes corrupted, and switches side.

**Blocked by:** 13

**Status:** done

- [x] Pools run from 0 to 100. Drain rates and the claim threshold are part of the Ring's data, not code (ADR-0005).
- [x] A holder whose will reaches zero becomes corrupted and switches side, and refuses to hand over the item they've claimed.
- [x] The chronicle notes a holder's will failing and the claim.
- [x] Tests with a fast drain show the claim happening. With the scenario's default rate, it doesn't happen within the milestone's span.

## Comments

**Done (agent):**

- Data: a character's `"pools": { "will", "hope" }` (0 to 100, decimals allowed, each 100 if left out). Item effects `{ "kind": "drain", "perDay": > 0 }` and `{ "kind": "claim", "willAtMost": 0-100 }`. Templates `corrupted` (`{date} {character}`, needed once a will can run out: an item drains or claims, or a will starts at 0) and `claim` (`{date} {holder} {item}`, needed once an item claims). The Ring drains 0.5 a day and claims at 0, so Frodo's will is at least 81 when any milestone run ends.
- Core: `Pool`, `Pools` (`Of`, `Adjust` clamps, `IsSpent`), `Character.Pools`, `Drain`, `Claim`, `ItemClaim(Tick, Item, Holder)`; `Run.PoolsOf`, `Run.Claims`. Pool changes go through internal `CharacterPools.Adjust`.
- Each tick, after escapes and before anchors, `ItemEffects.OneTick` drains every item's holder (unless killed), then `SettleWills`: in character order, each character who acts claims every held item whose threshold their will is at or below, and an active character whose will is spent or who claimed becomes corrupted. Entries: the will failing, then each claim, known to the factions of their company. No draws, so golden runs are unchanged.
- Decision: corrupted characters act and count for the side they switched to (design §5 "switches side", §10 "named characters on a side"). `StateRules.Acts` is Active or Corrupted; the ending rule counts characters who act. A corrupted character leaves their companions (company of one). The switch persists while subdued or killed, and an escapee is corrupted again (`CharacterStates.Freed`); only a change back to active restores the old side. Design §5/§10 and the glossary say so.
- Claim refusal: `ItemHolders.HandOver` (refused, null, while claimed) vs `Take` (force, used by captors; the claim lapses). Nothing hands over willingly yet, so the refusal is tested at `ItemHolders`.
- Seams under test: `ScenarioFile.Load` (`PoolsFileTests`, `ItemEffectFileTests`), `StateRules` (`StateRuleTests`), `Run` on `EncounterScenario`/`EndingScenario` (`DrainTests`, `ClaimTests`, `CorruptionTests`, `ClaimedItemTests`), `ItemHolders` (`ClaimedItemTests`), the milestone scenario and a copy with a fast drain (`OneRingTests`).
- Open: a corrupted character still searches for and tells their old faction, and hunters of their new side keep following them without falling upon them.
