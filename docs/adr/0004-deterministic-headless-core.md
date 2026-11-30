# A deterministic, headless .NET core, as in new-tellus

The simulation is a .NET 10 class library with no user interface, driven by a CLI. Any viewer only reads its state and event stream, and the core never references a viewer. All state in a run is a pure function of (scenario, seed, fate placements, engine version). This is enforced at build time with `BannedSymbols.txt` (RS0030) and a counter-based keyed random source copied from the sibling `new-tellus` repo. Determinism gives replays, reproducible bugs, golden-run tests, and the batch runs that tuning depends on. It's the layout already proven in `new-tellus`.

The viewer's technology is open. It was going to be Godot 4.7 in C#, as in `new-tellus`. A web viewer is just as good a candidate, because the viewer is mostly text and panels: the chronicle, the anchor panel, time controls and a 2D map. It's chosen when the viewer starts, after milestone 1. The core and the CLI stay .NET either way.

## Considered Options

- **TypeScript throughout, for example a Next.js app with the core in Node and the UI in a browser** (as in `mefa-sim`): rejected for the core. The .NET layout already enforces determinism at build time, while TypeScript would rely on lint rules. Philox4x64 also needs 64-bit integer arithmetic, which JavaScript numbers don't have, so the keyed random source would have to be rewritten and checked again rather than copied.
- **Sharing `KeyedRandom` as a package across repos**: rejected because a copy keeps the two repos independent.
- **For the viewer, still open:**
  - **Godot 4.7 in C#**, as in `new-tellus`. It's strongest at animation and a game-like feel.
  - **A web app** that plays back runs the CLI writes as JSON. This works because a run is fully described by its inputs, so changing a placement just means running it again. For a live connection, it could talk to a small local .NET server, or to the core compiled to WebAssembly. A plain React app built with Vite fits a local viewer; Next.js only pays off if runs are to be shown online.

## Consequences

Wall-clock time, `System.Random`, hash codes that vary between runs, and parallel loops fail the build. Saves and replays are just a scenario, a seed and the timestamped fate placements. Keeping the viewer open means a run's state and events should be plain data that can be written out as JSON, not something only a .NET viewer could read.
