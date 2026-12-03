# 10: Verdicts

**Part:** 5A

**What to build:** A scenario can decide its war by data, and the run plays on (spec, "Verdicts"; ADR-0003, amended; design §10).

**Blocked by:** 08

**Status:** done

- [x] `verdicts` each have an id, a side, conditions from the preconditions' vocabulary and a template.
- [x] They're checked after the sway phase and before the end conditions and the ending rule. The first in scenario order whose conditions hold is recorded once, as a turning point known to every faction.
- [x] If the ending rule leaves one side standing before any verdict has been recorded, it records one for that side.
- [x] The run plays on to its ending, and Fate can place while it does.
- [x] The snapshot and the run carry the verdict, and `run` prints it.
- [x] A scenario without verdicts plays as before.
- [x] The invented test world gains verdicts. Its golden run is regenerated only if this changes it, and the change is reviewed.
- [x] The Done section answers the Wheel of Time check in a line or two (ADR-0008, amended).
- [x] The slices' golden runs, target shares and speed checks, and the browser's golden-run check, pass unchanged.

**Done (agent), 3 December 2026:**

- **The data**, in `scenario.json` and never in a listed file (`ScenarioFile.Verdicts.cs`): `"verdicts": [ { "id": "...", "side": "side-id", "conditions": [ ... ], "template": "{date}: ..." } ]`. The conditions are read by the same code as an anchor's preconditions, `fired`, `notFired` and `armyAt` included. Errors: `verdicts[1].id must be present and unique, but is 'x'.`, `verdicts[1].id is 'x', which is one of the scenario's endings (good-wins, evil-wins, draw, undecided, deadline).`, `verdicts[1].side names 'x', which is not one of the scenario's sides ('good', 'evil').` (`neutral` too), `verdicts[1].conditions must have at least one condition.`, and a condition's own errors under `verdicts[1].conditions[0]`. I rule out the ending rule's ids because its verdict has the ending's id, and the end conditions' ids so that no report lists two things by one id.
- **Types.** `Verdicts/Verdict.cs`: `VerdictCondition(Id, Side, Conditions, Template)`, which `Scenario.Verdicts` holds, and `Verdict(Id, Side, Tick)`, which is `Run.Verdict`, or null. `Run.Verdicts.cs` records both kinds.
- **Rules.**
  - They're checked after the sway phase and once companions on hostile sides have parted, before the end conditions, by `AnchorEngine.Hold`, the test an anchor passes to roll. I opened that method up rather than move it to a class of its own, since `fired` asks for the engine's rolls and other tickets are editing the engine.
  - A verdict therefore sees the day's captures and changes of side, which anchors see only in the next day's roll. Its entry comes before the ending's if both fall on one day.
  - The entry is of the kind `verdict` and known to every faction.
  - The ending rule's verdict has the ending's id, such as `crown-wins`, and no entry of its own (`EndingRule.WinnerOf` gives the side). It's recorded only in a scenario that lists verdicts. A draw, an undecided run and an end condition give none.
  - Fate needed no change: she can place until the run ends, and a test shows it after a verdict.
- **The snapshot** has `verdict` (`id`, `side`, `tick`), and leaves it out of the JSON while there's none, so a scenario without verdicts writes the same JSON as before. `web/src/core/types.ts` has it as an optional field.
- **`run`** prints a line between the chronicle and the armies, such as `Verdict: the Crown side, by horde-broken on 15 Sowing 412.`, or `Verdict: none.`, in a faction's view too. Only a scenario with verdicts gets it (`VerdictReport`). The usage says so.
- **The Ember War** has two. `horde-broken` is the Crown's, with the Cinder Lamp destroyed and the Cinderwaste owned on the Crown's side. `lighthouse-dark` is the horde's, with Vellhaven owned on its side. Seed 1 is decided for the Crown on 15 Sowing (tick 14) and ends on 19 Sowing (tick 18), and the Kindler falls in between. In a variant the raiders take Vellhaven, so the war is decided for the horde on tick 3, and what the Crown wins later doesn't change that. In another the lamp can't be sunk, and the ending rule gives the verdict on the last day.
- **Expected files changed:** `the-ember-war.seed-1.txt` gains the verdict's entry on 15 Sowing and the `Verdict:` line with its blank line, and nothing else. Regenerated with the CLI and read. No slice's file changed, nor could one: no slice lists verdicts, and without them nothing is checked, recorded or printed.
- **Wheel of Time check.** It survives: a verdict is any side of any number, decided by any conditions together, such as the Dark One's prison sealed again and a certain character dead. It can't say that two sides win together, or that the war goes on in a later book: that would be a new scenario.
- **Tests.** `Verdicts/VerdictTests` (12), `Verdicts/VerdictFileTests` (18), `Snapshots/VerdictSnapshotTests` (2), `Cli/VerdictLineTests` (5) and 3 more in `InventedWorld/EmberWarTests`. `Verdicts/VerdictScenario` adds verdicts to any test scenario.
- **Docs.** design.md §8 (what the sway phase comes before), §10 (verdict conditions, when they're checked, the ending rule's verdict) and §12 (the CLI). The glossary had both terms already.
- **Merge.** Merged `m5-one-world` with ticket 01. It conflicted in `AnchorEngine.Roll`, where its count of anchors considered stays and the test is `Hold`, and in design.md's line on the CLI. Checking verdicts isn't counted as work. Then merged it with ticket 05, whose new test in `EmberWarTests` stands beside mine, and with ticket 13, without conflicts. The regenerated golden run differs from theirs only by the three lines above.
- **Checks**, on the merged tree. `dotnet build -c Release`: 0 warnings. `dotnet test -c Release`: 2,125 passed, 0 skipped, 0 failed (40 of them new here), target shares and speed checks among them. `compare-slices.sh` with 100 seeds and batches of 1,000: 900 runs and 9 batches, none differ. In `web/`: typecheck clean, 46 tests pass, `npm run golden` 8 of 8, and all 43 smoke checks are ok.
- **For later tickets:**
  - 11: `Run.Verdict` is set on the tick that decides, after which a batch can stop. With the ending rule's verdict the run is over on that tick too, so such a run has both a verdict and an ending. Count verdicts by `Scenario.Verdicts` in order, then by `EndingRule.Endings`, since the ending rule's has the ending's id. `web/src/watch/pacing.ts` doesn't know the kind `verdict` yet, so the viewer treats the entry as routine until it joins the turning points. The ending rule's verdict has no entry, so its card comes from the snapshot or is the ending's own.
  - 11: the Ember War at seed 1 has four days of aftermath to play past the verdict.
  - 09: `horde-broken` needs the lamp destroyed and the Cinderwaste in the Crown's hands. If the lamp's new effects move seed 1's battles, the verdict's day moves with them, and `EmberWarTests` pins it.
  - 14: an anchor that hasn't rolled can still be placed on after the verdict. My test of it uses the old price.
  - 27: the Ring's two verdicts are `itemDestruction` with `true`, and `heldBy` with `"character": "sauron"`. They go in `scenario.json`.
