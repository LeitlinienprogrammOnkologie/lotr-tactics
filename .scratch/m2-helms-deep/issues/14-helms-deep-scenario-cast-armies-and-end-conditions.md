# 14: Helm's Deep scenario: cast, armies and end conditions

**What to build:** The milestone scenario plays without anchors yet (spec, "Scope and slice" and "Map and scenario data"). It starts on 2 March 3019 on the Westfold map, with dates verified against Appendix B. The cast is Théoden, Éomer, Aragorn, Legolas, Gimli, Gamling, Háma, Erkenbrand, Gandalf and Saruman. The armies are Isengard's host, Rohan's éoreds with Théoden, the Hornburg's garrison and Erkenbrand's Westfold riders, with owners, fortifications, goals, route preferences and starting `battles` values. It ends when the Hornburg falls to Isengard, when Isengard's armies are broken, at a date cap, or under the ending rule. All chronicle templates are in our own words.

**Blocked by:** 04, 05, 07, 09, 13

**Status:** ready-for-agent

- [ ] The scenario loads and completes over many seeds, ending by one of its end conditions or the ending rule.
- [ ] A cast test checks the characters, factions, sides, armies, owners and fortifications against the spec.
- [ ] A golden-run test pins the chronicle for one seed, generated from a real run through the CLI.
- [ ] Without anchors, Isengard's host marches on the Westfold and the king's company makes for the Hornburg in most runs, which a batch test shows.
- [ ] Strengths start from what the books describe (Isengard's host in the thousands, the Hornburg's defenders far fewer), and the reasons are noted for the tuning document.
- [ ] No Middle-earth content enters the engine, and the engine content checks pass.
