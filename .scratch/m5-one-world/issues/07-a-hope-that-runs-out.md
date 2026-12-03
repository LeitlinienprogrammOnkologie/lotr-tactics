# 07: A hope that runs out

**Part:** 5A

**What to build:** An active character whose hope reaches 0 gives up, with their own entry, as a will that runs out corrupts (P8; design §5).

**Blocked by:** None, can start immediately

**Status:** done

- [x] It happens at the same point of the day as a failing will, in the scenario's order of characters, and a character can do only one of the two that day. The Done section records which comes first.
- [x] The `gaveUp` template is needed once a hope can run out, and the load error says why.
- [x] Giving up this way can be undone as any other giving up can, by an anchor that restores them.
- [x] If a slice's golden run moves, the rule becomes scenario data, off in the slices, and the Done section says so.
- [x] The invented test world gains a character whose hope runs out. Its golden run is regenerated only if this changes it, and the change is reviewed.
- [x] The Done section answers the Wheel of Time check in a line or two (ADR-0008, amended).
- [x] The slices' golden runs, target shares and speed checks, and the browser's golden-run check, pass unchanged.

**Done (agent), 3 December 2026:**

- **The rule.** `ItemEffects.SettlePools` (was `SettleWills`) settles wills and hopes in one pass over the characters who act, in the scenario's order: once a day after the item effects, and again after each anchor that fires. It returns `PoolFailure` (was `WillFailure`; the anchor outcome `WillFailed` is now `PoolFailed`), whose `Change` can be a change to gave up. The entry uses the `gaveUp` template, and is known to the factions of those travelling with them, as a failing will's is. They stay where they are, in their company, and keep what they carry.
- **Will comes first.** One whose will is spent too, or who claims an item, is corrupted and doesn't give up. That leaves every outcome of a will or a claim as it was, and an item still takes someone who has no hope left.
- **Only one of the two that day** also holds across the day's several settlings. Someone corrupted today whom an anchor makes active again the same day gives up the next day at the earliest, and the other way round, claims included. Any change to corrupted or gave up that day counts, an anchor's `changeState` too. Doing the *same* thing twice in a day is still possible, as it was for a will.
- **Who it waits for.** A subdued character with no hope left gives up once they're free. A corrupted one doesn't, unless redeemed with their hope still at 0.
- **Undoing it.** An anchor's `changeState` to active restores them. If their hope is still 0 they give up again in the same firing, as someone redeemed at will 0 is corrupted again, so the anchor raises hope too, in either order, since the settling follows all its effects. This is a line in the format's documentation, not a load error. Hope that rises doesn't restore anyone by itself.
- **The template.** `templates.gaveUp` is needed by an anchor's `adjustPool` that lowers a hope, or a starting hope of 0: `templates.gaveUp is needed, because a hope can run out: anchors[1].effects[1] lowers it.` and `…: characters[1].pools.hope starts at 0.` (`CheckGaveUpTemplate` in `ScenarioFile.Pools.cs`, called right after `WithAnchorTemplates`, which still reads the template and gives its own error for a `changeState` to gave up). Incidents stop at 1 and items drain only will, so neither needs it.
- **The slices didn't move**, so the rule stays for every scenario and no data switches it off. No slice anchor lowers a hope or makes anyone give up, no slice character starts at hope 0, and incidents never spend a pool, so no hope there can be 0.
- **The Ember War**: the character is **Edda Marl**, who was there already. Until now the anchor `the-margrave-yields` made her give up for good. Now a new anchor, `word-of-the-bargain`, takes 45 of her 75 hope the day her lord turns on the Queen, and `the-margrave-yields` takes the last 30, so she gives up on the same day as before, but through her hope, where she stands, and not for good. Golden run regenerated and read: one new line (11 Sowing, the new anchor) and one reworded line (14 Sowing, which had her leaving Quillmere, though she never moved). Every other line is as it was, the closing army and faction lines included.
- **Wheel of Time check**: it survives. It knows only hope, a state and an anchor, so a hero broken by what he has done, and brought back by a later event, is one anchor that lowers hope and one that restores him. Hope that falls because a bonded companion dies needs an anchor for each pair today, and would be a rule on the bond later.
- **Tests** (run seam). `Runs/GivingUpTests` (11): spent by an anchor or at the end of the day, the entry and its knowers, the scenario's order, both pools spent, one of the two a day in both directions, restored with hope raised before or after, restored without, hope raised alone, and subdued. `Scenarios/GivingUpFileTests` (3): the template and its errors. `InventedWorld/EmberWarTests`: Edda Marl's hope running out, and a control where 10 hope is left, she stays in the war and the Marches don't fall. I checked that the tests fail when hope comes before will, and when one who gave up that day can still claim. No existing test needed the template added.
- **Docs.** design.md §5 (after the character states) says how giving up works. Doc comments in `ScenarioFile.Pools`, `ScenarioFile.AnchorEffects`, `AdjustPool`, `AnchorEngine`, `Run.SimulateTick` and `ScenarioTemplates.GaveUp`.
- **Merge.** The tip of `m5-one-world` had not moved from my base (89080f9), so there was nothing to merge.
- **Checks.** Release build with 0 warnings. `dotnet test`: 1,895 passed, none skipped or failed, the target shares and speed checks among them. `baseline/compare-slices.sh` with 100 seeds and batches of 1,000: 900 runs and 9 batches, none differ. In `web/`: typecheck clean, `npm test` 44 passed, `npm run golden` 7 of 7, `npm run smoke` all checks ok ("The page works.").
- **For later tickets:**
  - 09: lower hope through `CharacterPools.Adjust(…, Pool.Hope, …)` before `SettlePools` in `ItemEffects.OneTick`, and who gives up is settled. Add the items to `CheckGaveUpTemplate`, since the maker's drain can make a hope run out.
  - 09, 10, 18: `word-of-the-bargain` is the Ember War's seventh anchor, right after `the-margraves-bargain`, so indexes such as `anchors[3]` have moved by one.
  - 23, 27: an anchor that restores someone in despair must also raise their hope.
