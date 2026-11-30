# 01: Solution scaffold with build-time determinism bans

**What to build:** The empty project that every later ticket builds on, laid out like the sibling `new-tellus` repo (design §12, ADR-0004): a core library with no user interface, a CLI, and an xUnit test project. Calling a non-deterministic API fails the build, and all randomness goes through the counter-based keyed random source copied from `new-tellus`. Running the CLI with no arguments prints its usage.

**Blocked by:** None (can start immediately)

**Status:** done

- [x] The solution builds with a pinned .NET 10 SDK, as `new-tellus` does, and the test project runs green.
- [x] Banned APIs fail the build: `System.Random`, wall-clock time, `Guid.NewGuid`, `Stopwatch`, hash codes that vary between runs, and parallel loops. A probe project that calls one of them demonstrably fails to build, and it's kept out of the solution.
- [x] The keyed random source is copied from `new-tellus` with its tests, not referenced. The same key and counter always give the same draw.
- [x] The core library references neither the CLI nor Godot.
- [x] The CLI prints its usage and exits with 0.

## Comments

**Done (agent):**

- Layout: `LotrTactics.slnx` with `src/LotrTactics.Core` (namespace `LotrTactics.Core`), `src/LotrTactics.Cli` (executable `lotr-tactics`) and `tests/LotrTactics.Tests` (xUnit, covering the core and the CLI). `global.json` pins SDK 10.0.100 with `latestFeature` roll-forward, and `Directory.Build.props` applies to every project, as in `new-tellus`.
- Bans: `BannedSymbols.txt` has `new-tellus`'s list plus `TimeProvider.System` and the hash-code overloads `new-tellus` misses. A probe build showed that `M:System.String.GetHashCode` only catches the parameterless overload, so the `StringComparison` and span overloads, `StringComparer.GetHashCode`, `object.GetHashCode` and `RuntimeHelpers.GetHashCode` are listed explicitly.
- Probe: `tests/banned-call-probe` calls every banned symbol, one per line, each marked `// RS0030: <doc ID>`. `BannedCallTests` (trait `Category=Build`) checks that the markers match `BannedSymbols.txt` exactly, and that building the probe fails with RS0030 on every marked line and with no other error. So a ban that is mistyped or has no probe line fails the tests.
- Random source: `LotrTactics.Core.Randomness` (`KeyedRandom`, `Philox4x64`) is copied with its tests: the published Philox known answers, the five pinned key vectors, order independence and the uniform range. `tools/gen_key_vectors.py` is the independent numpy reference for the key vectors, and still reproduces them.
- CLI: `Program.Run(args, output, error)` prints its usage and returns 0 for no arguments, `help`, `-h` or `--help`. An unknown command writes to standard error and returns 2.
