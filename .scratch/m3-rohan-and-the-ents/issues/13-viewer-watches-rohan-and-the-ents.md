# 13: The viewer plays Rohan and the Ents

**What to build:** Rohan and the Ents can be picked and watched in the viewer (spec, "Run snapshot and viewer").

- It's added to the scenario list.
- The Fangorn and the Westfold positions are copied for the page by `npm run core`.
- Its places' descriptions and the new characters' portraits work as for the other slices. Treebeard and Gríma get portrait prompts in `docs/portrait-prompts.md`; the images themselves are the user's to generate.
- The shared `golden-runs.json` gains the scenario's golden runs, so the WebAssembly check covers it.

**Blocked by:** 11, 12

**Status:** ready-for-agent

- [ ] Rohan and the Ents loads and plays in the viewer. The map draws the new places, the faction panel shows Fangorn moving through the Entmoot, and Théoden shows as dominated by Gríma until he's freed.
- [ ] Characters without a portrait show their initials, as now.
- [ ] `npm run golden` checks the new scenario's golden runs in the browser and matches .NET.
- [ ] `npm run typecheck`, `npm test` and `npm run smoke` pass.

## Comments
