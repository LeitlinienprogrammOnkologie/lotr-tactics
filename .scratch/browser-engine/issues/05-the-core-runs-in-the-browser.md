# 05: The core runs in the browser

**What to build:** A thin path from end to end that proves the core in the browser ([ADR-0004](../../../docs/adr/0004-deterministic-headless-core.md), amendment of December 2026). A new project compiles the core to WebAssembly and exposes it to JavaScript. A bare Vite + React page runs it in a Web Worker, steps a run, shows its chronicle and lets Fate place on an anchor while it plays. This is not the viewer: no map, no styling, no time controls beyond stepping.

**Blocked by:** 01, 02, 03, 04

**Status:** ready-for-agent

- [ ] `src/LotrTactics.Web.Engine` (`Microsoft.NET.Sdk.WebAssembly`, `browser-wasm`) references the core and exports to JavaScript, with JSON in and out: start a run from scenario text and a seed, step one or more ticks, place, withdraw, take a snapshot, and read chronicle entries after a given one. It's in the solution, and builds with the interpreter alone (no `wasm-tools` workload needed).
- [ ] The layout tests also check that the core references neither the engine project nor anything WebAssembly-specific.
- [ ] `web/` is a Vite + React + TypeScript app. It loads the engine in a Web Worker, reads a slice scenario from `data/`, steps the run, lists its chronicle and its anchors, and can place on an anchor while the run plays. The page stays responsive while a run plays to its end.
- [ ] **Golden runs in the browser:** a scripted check (Node or a headless browser, whichever runs from one command) plays the golden runs through the WebAssembly engine and compares their chronicles with the golden files byte for byte.
- [ ] The README or `web/`'s own notes say how to build and start it in two or three commands.

## Notes

- Only the `wasm-tools` workload's ahead-of-time compilation needs installing (it isn't installed here, and installing it may need admin rights). Leave it out unless the interpreter turns out too slow, and say so in the comments if it does.
- The ME-GIS-derived positions in `data/gis/positions/` must not be published (design §13). The page reads them locally, if at all, and nothing is deployed.
