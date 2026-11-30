# A deterministic, headless .NET core with a Godot viewer, as in new-tellus

The simulation is a .NET 10 class library with no user interface, driven by a CLI. A Godot 4.7 C# viewer only reads its state and event stream. All state in a run is a pure function of (scenario, seed, fate placements, engine version). This is enforced at build time with `BannedSymbols.txt` (RS0030) and a counter-based keyed random source copied from the sibling `new-tellus` repo. Determinism gives replays, reproducible bugs, golden-run tests, and the batch runs that tuning depends on. It's the layout already proven in `new-tellus`.

## Considered Options

- **TypeScript throughout, with the core in Node and the UI in a browser** (as in `mefa-sim`): rejected in favour of the layout that already enforces determinism at build time, plus Godot for the map view.
- **Sharing `KeyedRandom` as a package across repos**: rejected because a copy keeps the two repos independent.

## Consequences

Wall-clock time, `System.Random`, hash codes that vary between runs, and parallel loops fail the build. Saves and replays are just a scenario, a seed and the timestamped fate placements.
