# web: the core in the browser

A bare Vite + React + TypeScript page that runs the core as WebAssembly in a Web Worker (ADR-0004, amendment of
December 2026). It starts a run of a slice scenario, steps or plays it, lists its chronicle and its anchors, and lets
Fate place on an anchor or withdraw while the run plays. It is not the viewer yet: no map, no styling.

Needs the .NET SDK (no workloads) and Node 24 or later.

```sh
cd web
npm install
npm run dev        # publishes the core, copies it and the data into public/, and serves the page
```

`npm run build` makes the same page in `dist/`, and `npx vite preview` serves it. Nothing is deployed.

## Checks

- `npm run golden`: plays the golden runs that `tests/LotrTactics.Tests/GoldenRuns/golden-runs.json` defines, as the
  .NET golden-run tests do, through the core in WebAssembly under Node, with Fate's inputs made live on their ticks,
  and compares each chronicle with the golden file's, byte for byte. The CLI's army and Fate reports after the
  chronicle are not compared: they are the CLI's, not the core's.
- `npm run smoke`: builds the page and drives it in headless Microsoft Edge or Chrome, whichever is installed
  (playwright-core, no browser download). It plays a run to its end, places while it plays, and fails on any long task
  on the page (50 ms or more) or a gap of 100 ms or more between animation frames.
- `npm run typecheck`.

`dotnet test` doesn't run these, so the .NET suite needs no Node.

## How it fits together

- `src/LotrTactics.Browser` (in the solution) compiles the core to WebAssembly with the interpreter and exports
  `RunExports` to JavaScript: start, step, place, withdraw, snapshot and chronicle pages, strings and JSON in and out.
- `npm run core` (`scripts/core.ts`) publishes it in Release and copies `_framework/` into `public/`, with the
  scenario, map and calendar files from `data/`. It never copies `data/gis/`: positions derived from ME-GIS stay local
  (design §13). Both copies are gitignored.
- `src/core/core.ts` wraps the exports in typed calls; the worker (`src/core/worker.ts`) and the golden check
  both use it. The page (`src/App.tsx`) only talks to the worker (`src/core/protocol.ts`).
- While a run plays, the worker simulates a tick, posts the snapshot and the new chronicle entries, and waits 300 ms
  before the next, so a placement the page sends takes effect on the next tick.
