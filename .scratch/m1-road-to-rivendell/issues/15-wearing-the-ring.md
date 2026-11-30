# 15: Wearing the Ring: hidden from the eye, seen by the Eye

**What to build:** The worn effect (design §5). While the holder wears the item, they get a large stealth bonus, drain speeds up, and each use sends a signal to the named faction (Mordor) that becomes a sighting. The Ring-bearer's utility AI decides when to put it on, for example to escape a losing encounter.

**Blocked by:** 14

**Status:** done

- [x] The stealth bonus, the faster drain and the faction the signal goes to are all item data.
- [x] A signal gives the named faction a sighting immediately, wherever the holder is.
- [x] The utility AI weighs the chance of escaping against the signal and the extra drain. Tests show the Ring-bearer wearing it in a losing encounter but not on a quiet road.
- [x] The chronicle records the Ring being put on, tagged as known to the holder's faction and, through the signal, to Mordor.

## Comments

**Done (agent):**

- Data: item effect `{ "kind": "worn", "stealthBonus": > 0, "extraDrain": >= 0, "signalTo": "faction-id" }` -> `Worn(StealthBonus, ExtraDrain, SignalTo)`; `signalTo` must name a scenario faction. Template `worn` (`{date} {holder} {item}`), needed once an item has a worn effect; `corrupted` is also needed once a worn effect has `extraDrain > 0`. Milestone Ring: stealth bonus 5, extra drain 5, signal to `mordor`; template in our own words.
- When: so far only in an encounter. A character at risk who holds a wearable item decides before the contests (`Runs/Wearing.cs`): worth = chance of slipping away (stealth + bonus vs the enemy's best perception) x chance of not fighting free, minus the signal cost (`Wearing.SignalCost` = 0.5, only if the signal faction is on the opposing side and has no one in the company falling upon them) minus the will cost (extra drain / will left above the item's claim threshold). Puts it on if worth > 0. Worn, they first try to slip away (stream "encounter slip"); failing, they fight as before. Worn lasts the rest of that day: one use, one signal, one extra drain.
- Signal: the named faction learns a sighting of the holder's company where it stands (searcher = the item id) and that the holder holds the item, wherever they are. Entry "puts on" written right after the encounter entry, known to the holder's company's factions plus the signal faction.
- Plain data: `ItemWorn(Tick, Item, Holder)`, `Run.Wearings`. The extra drain falls on the wearer (even if the item is taken later that day); the base drain on the end-of-day holder.
- Seams under test: `ScenarioFile.Load` (`WornFileTests`), `Run` on `EncounterScenario` with a third faction, the watchers (`WearingTests`: losing encounter, slip, signal, extra drain, quiet road, winning encounter, signal cost, will cost), and the milestone scenario (`WearingTheRingTests`). Decision tests were mutation-checked (each cost term zeroed fails its test).
- Effect on the milestone (1,000 seeds): Bree 93.4%, ring lost 5.7%, out of time 0.9% (was 66.9 / 30.7 / 2.4): Frodo now slips away from most fights with the riders. Unchanged after merging ticket 16 (lure). For tickets 19/20 to tune.
- Open: the stealth bonus is not applied in detection, because nothing wears an item before the day's detection (a "wear to hide" use would add it as a `Detection` modifier). Design §9's "large bonus to the hunters if the Ring is worn" is read as the signal itself; the bonus applies against the signal faction's own searchers too, so the riders do not see through it.

**Follow-up (agent): the signal faction sees the wearer better**

- Closes the "Open" point above: design §9's "large bonus to the hunters" now holds. Worn data gains `"signalledBonus": >= 0` (0 if left out) -> `Worn.SignalledBonus`. `Worn.BonusAgainst(faction)` = the stealth bonus against ordinary eyes, `-SignalledBonus` against a character of the `signalTo` faction. `Wearing.SharpestEyes(enemy, worn, ...)` picks the enemy's active character who sees the wearer best (perception minus that bonus); both the slip contest (`Encounters`) and the decision (`Wearing.SlipChance`) use it. Detection is untouched: nothing is worn when it runs, and a "wear to hide" use would apply `BonusAgainst` per searcher there.
- Milestone Ring: `signalledBonus` 5. Against a rider (perception 7, Mordor) a wearing Frodo slips away 3% of the time (was 82%), which is never worth 5 of his will, so he no longer puts it on in the milestone. 1,000 seeds: Bree 66.9%, ring lost 30.7%, out of time 2.4% (was 93.4 / 5.7 / 0.9), the same as before this ticket, since an unworn Ring draws nothing from "encounter slip". For tickets 19/20: if Weathertop should see the Ring worn, it needs an anchor or the Ring's pull to make Frodo put it on, not his own choice.
- Tests: `WornFileTests` (read, default, rejected), `WearingTests` (slip contest against ordinary eyes, the signal faction, and its bonus; the decision before the signal faction's eyes), `WearingTheRingTests` (data; Frodo never wears it against the riders). Two older `WearingTests` that signalled to the attacker now signal to the watchers / the walker's own faction.
