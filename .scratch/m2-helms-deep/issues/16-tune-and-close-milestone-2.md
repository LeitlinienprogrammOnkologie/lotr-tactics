# 16: Tune and close milestone 2

**What to build:** Batch runs tune the Helm's Deep scenario until the Hornburg holding, the canonical outcome, is the most common but not certain. Then the milestone closes on its exit checks (spec, "Further notes"; design §15). The starting proposal is the Hornburg holding in 60–75% of runs, falling in 20–35%, and time running out in at most 15%, but the targets are agreed with the user first.

**Blocked by:** 12, 15

**Status:** done

- [x] Target shares are agreed with the user before tuning.
- [x] A batch report over two separate ranges of at least 1,000 seeds each meets the agreed targets, and a test checks them on both.
- [x] Fate placements visibly move outcomes. A test shows, for example, that lowering the dawn arrival or the Huorns raises the share in which the Hornburg falls.
- [x] The speed check passes: 1,000 Helm's Deep runs in under a minute.
- [x] A tuning document records the final numbers, what was tried and the reasons, as milestone 1's did.
- [x] Design §14 records the Helm's Deep slice, and §16 the battle starting values. An ADR records that battles are fought only at places.
- [x] Every exit check is an automated test, and the whole suite passes, milestone 1's included.

## Comments

**Decisions by the user (1 December 2026):** ticket 15's six anchors and their base probabilities are approved as drafted, as the starting point for tuning. Targets, over seeds 1–1,000 and again over 1,001–2,000, with no fate placements: the Hornburg holds in 60–75% of runs, falls in 20–35%, and time runs out in at most 15%.

**Done (agent):**

- **Final shares** (`docs/m2-tuning.md`): holds 65.3% / falls 25.8% / time 8.9% on seeds 1–1,000; 67.3% / 26.2% / 6.5% on seeds 1,001–2,000; 65.4% / 27.1% / 7.5% on seeds 1–5,000. No run ends by the ending rule.
- **Data change**: `huorns-gather`, `dawn-at-the-hornburg` and `huorns-swallow-the-host` from 90% to 95%. The canonical outcome needs five anchors firing in a chain, so each multiplies into the holding share, and the undecided share came almost entirely from the two Huorn anchors. Every battle value, strength and morale is unchanged: the tuning document's table shows they move the endings only through where Erkenbrand ends up at the Fords, or by turning falls into time running out, never into holding.
- **Engine fix (test-first)**: the walls now shelter the garrison's characters as they shelter its armies. In a battle, the battle danger to a character of the place owner's side is divided by `1 + fortificationsFactor * fortifications` (`Battles.ProtectionOf`, used by `BattleRisk`); besiegers and overrun companies get no shelter (`BattleRiskTests.TheWallsShieldTheGarrisonsCharactersAsTheyShieldItsArmiesButNotTheBesiegers`). It hardly moves the endings but halves the kings' and heroes' deaths (Théoden killed 22.7% to 11.6%). Design §9 and §16 updated.
- **Tests**: `GoldenRuns/HelmsDeepTargetTests` (the three shares on both seed ranges; lowering the dawn by 50 raises falls by at least 20 points; lowering the Huorns by 50 lowers holds by at least 20 points), `BatchSpeedTests.AThousandRunsOfHelmsDeepFinishInUnderAMinute` (about 2.4 s). `DawnAtTheHornburgTests.FatePlacementsOnTheDawnMoveHowOftenTheHornburgFalls` now asks for at least 1 point less falling with help certain, not 3, since help is already 95%.
- **Golden runs**: `helms-deep.seed-1.txt` is unchanged. `helms-deep.seed-1.placements.txt` was regenerated with `dotnet run --project src/LotrTactics.Cli -- run data/scenarios/helms-deep.json --seed 1 --place hornburg-stormed:+30 --withdraw hornburg-stormed@1 --place huorns-gather:-50@1 --place dawn-at-the-hornburg:+10@3`: Gamling is now killed rather than taken on 6 March (the walls), and the Huorns roll at 45% rather than 40%.
- **Docs**: `docs/m2-tuning.md` (new), `docs/m2-anchors.md` (probabilities, tables, notes), design §14 (a tuning line) and §16 (shelter, Helm's Deep's battle danger, link to the tuning document). ADR-0006 already records battles only at places, so no new ADR.
- **Exit checks**, each a test: golden runs (`HelmsDeepGoldenRunTests`, `HelmsDeepFateGoldenRunTests`), per-anchor tests and the anchor review list (ticket 15), the cast test (ticket 14), target shares and Fate (`HelmsDeepTargetTests`), the speed check (`BatchSpeedTests`), the CLI army lines and batch tallies (tickets 01, 12), the engine content check (`EngineContentTests`), and milestone 1's goldens, targets and speed check, unchanged. The whole suite passes (1,055, 4 skipped for missing map layers).
- Gaps left (in the tuning document): the battle rules never break a host this size, so help without the Huorns always runs to the date cap; two close place goals still make an army oscillate (ticket 14); belief age is still ignored (ticket 09), with no sign in this slice that it matters.
