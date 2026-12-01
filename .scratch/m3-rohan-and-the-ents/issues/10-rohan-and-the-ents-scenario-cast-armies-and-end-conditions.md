# 10: Rohan and the Ents scenario: cast, factions, armies and end conditions

**What to build:** The milestone scenario, `data/scenarios/rohan-and-the-ents.json`, plays without anchors yet (spec, "Scope and slice" and "Map and scenario data"). It runs on the Fangorn and the Westfold map from **30 February 3019** to a date cap on **7 March 3019**, with dates checked against Appendix B. All chronicle templates are in our own words.

**Factions:**
- Rohan: good at +80, led by Théoden then Éomer, with a resistance, caring about its Westfold places.
- Isengard: fixed at −100, led by Saruman.
- Free Peoples: fixed at +100.
- Fangorn: neutral at about +40, led by Treebeard, with a resistance, caring about the edge of Fangorn, Derndingle and the western eaves.

**Cast and starting places:**
- Treebeard, Merry and Pippin at Derndingle. The hobbits are envoys to Fangorn.
- Gandalf, Aragorn, Legolas, Gimli and Éomer at the edge of Fangorn.
- Théoden at Edoras, dominated by Gríma, with Háma. Gríma is an envoy to Rohan.
- Gamling in the Hornburg, Erkenbrand at the Fords and Saruman in Isengard.

**Armies:**
- Saruman's Uruk-hai and Dunlendings holding Isengard.
- Isengard's garrison.
- Saruman's tree-fellers at the western eaves.
- The Hornburg's garrison under Gamling.
- Erkenbrand's Westfold riders at the Fords.

**End conditions:**
- the Hornburg owned by Isengard
- Isengard's armies broken
- the date cap

**Blocked by:** 02, 05, 06, 07, 09

**Status:** ready-for-agent

- [ ] The scenario loads and completes over many seeds, ending by one of its end conditions or the ending rule.
- [ ] A cast test checks:
  - characters, factions, dispositions, fixed flags, sides, leaders and successions
  - resistances and cares
  - Théoden's dominator
  - armies, owners and fortifications
- [ ] A golden-run test pins one seed's chronicle, generated from a real run through the CLI.
- [ ] Without anchors, a batch test shows the following in most runs:
  - the tree-fellers' harm and the hobbits' contests move Fangorn toward good
  - Théoden stays dominated and Rohan stays on the good side
  - the host stays in Isengard
- [ ] Strengths start from Helm's Deep's. The Ents' and tree-fellers' starting strengths, and the reasons for them, are noted for the tuning document.
- [ ] Every army has one place goal (milestone 2's oscillation lesson).
- [ ] No Middle-earth content enters the engine. `EngineContentTests` gains the new names (Fangorn, Treebeard, Gríma, Derndingle, Entmoot and so on).
- [ ] Design §14 records the slice.

## Comments
