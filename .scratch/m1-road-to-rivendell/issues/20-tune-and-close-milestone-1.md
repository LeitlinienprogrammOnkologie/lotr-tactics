# 20: Tune and close milestone 1

**What to build:** Batch runs tune the milestone scenario until the canonical outcome is the most common but not certain. Then the milestone closes on its exit checks (design §15).

**Blocked by:** 07, 08, 19

**Status:** done

- [x] Target rates are agreed with the user before tuning, such as how often the Ring-bearer should reach Rivendell and how often the Ring should be lost.
- [x] A batch report over at least 1,000 seeds meets the agreed targets. The final numbers and the reasoning behind them are recorded.
- [x] Fate placements visibly move outcomes. A test shows, for example, that lowering the Ford of Bruinen anchor raises the rate at which the Ring is lost.
- [x] The golden-run test pins the milestone scenario's chronicle for a fixed seed.
- [x] The speed check passes: 1,000 milestone runs in under a minute.
- [x] Every exit check is an automated test, and all of them pass.

## Comments

**Done (agent):**

- Targets: the user delegated the target rates to the orchestrator on 30 November 2026 and asked not to be asked anything more, so they were set on the user's behalf. As written in the hand-over notes: over at least 1,000 seeds with no fate placements, "The Ring-bearer reaches Rivendell (the canonical outcome): 55–70%, aiming for about 60%. It must be the most common outcome, and never certain." "The Ring is lost to the enemy: 15–30%." "The date end condition (30 October 3018) or any ending-rule ending: at most 15% combined." "Each anchor that canon needs fires often enough to be the usual story when its preconditions arise." "Fate placements visibly move outcomes: lowering the Ford of Bruinen anchor raises the Ring-lost rate."
- Tuning, anchor probabilities only: `black-riders-in-the-shire` 85% to 90%, `glorfindels-ride` 80% to 90%, `ford-of-bruinen` 80% to 85%, `the-nine-at-the-ford` 50% to 40%. Reasons, the alternatives measured (ratings, the Witch-king's start, caution, Strider, Weathertop) and why they were left are in `docs/m1-tuning.md`; `docs/m1-anchors.md` has the new probabilities and table.
- Seeds 1 to 1,000: Rivendell 69.9%, Ring lost 29.9%, out of time 0.2% (before: 63.7%, 36.1%, 0.2%). The five anchors from the books fire in 72% to 89% of the runs where they roll; the Nine at the Ford in 44%. Over 5,000 seeds: 70.7%, 29.1%, 0.2%.
- The ranges only just meet: nothing in milestone 1 makes time run out except odd runs, so Rivendell and Ring lost add up to 99.8% and the two ranges touch only at 70/30. The scenario sits there, within a seed of both edges on the tested range, and about 60% at Rivendell is out of reach without a third way for runs to end. Any engine or scenario change that moves a few runs will need re-tuning or wider ranges.
- Fate, with the scenario's budget of 12: the flood lowered by 50 (5 points) raises the Ring-lost share to 40.9%; Weathertop lowered by 70 (7 points) lowers it to 20.6%.
- Exit checks, all automated and green: `MilestoneTargetTests` (new: the three ending shares and the most common ending, the canonical anchors' firing when rolled, and the two fate placements, each through `Batch.Complete` on seeds 1 to 1,000); `RoadToRivendellTests.TheGoldenRunPinsTheChronicle` (both golden files regenerated from the CLI after tuning and came out byte for byte the same); `BatchSpeedTests` (1,000 runs in about 2 s in Debug).
- Seams under test, chosen on the user's behalf: `Batch.Complete` over the milestone scenario, with and without real fate placements paid from its own budget; the CLI `run` (goldens) and `batch` (speed) commands, as tickets 07, 08 and 19 already built them.

**Targets revised and re-tuned after the code review (agent, review fix pass):**

- The orchestrator revised the targets on the user's behalf after this ticket, since the user had delegated them and asked not to be asked again. The first ranges were inconsistent: almost no run ends a third way, so "Rivendell 55–70%" and "Ring lost 15–30%" could only both hold at exactly 70/30. The intent is unchanged (the canonical outcome is the most common, never certain). The revised targets: Frodo reaches Rivendell in 60–75% of runs and it is the most common ending; the Ring is lost in 20–40% (widened from 25% because the non-canonical `the-nine-at-the-ford` drops to a near-zero probability per design §3, so losses must come from the mechanics); time or the ending rule ends at most 15%; Fate visibly moves outcomes; and both seed ranges, 1–1,000 and 1,001–2,000, must meet them.
- The review fixes moved the batch (encounters only by companies that want them, at-place anchors taking effect at the place, detection reaching a day along the routes from a place, the lure steering travel, the Nine at 2%): Rivendell 76.7% and 76.9%, Ring lost 23.3% and 23.1% on the two ranges, above the Rivendell ceiling.
- Re-tuned through data only: the Nazgûl's hunt goals widen their search by 2.5 travel days for each day a sighting has been stale, up from 1, since they ride. Seeds 1–1,000: Rivendell 69.7%, Ring lost 30.3%, nothing else; seeds 1,001–2,000: 70.1%, 29.9%; 5,000 seeds: 69.4%, 30.6%. The levers tried and why they were left are in `docs/m1-tuning.md`.
- Fate, within the budget of 12: raising the Nine at the Ford by 50 (5 points) raises the share lost to 37.5%; lowering Weathertop by 70 (7 points) lowers it to 27.3%. Lowering the flood no longer moves it, since a missed flood now mostly lets Frodo walk on.
- `MilestoneTargetTests` checks the revised targets on both seed ranges, and the two Fate levers. The golden runs were regenerated from the CLI.
