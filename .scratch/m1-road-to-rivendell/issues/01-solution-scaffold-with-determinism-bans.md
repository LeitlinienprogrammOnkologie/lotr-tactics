# 01: Solution scaffold with build-time determinism bans

**What to build:** The empty project that every later ticket builds on, laid out like the sibling `new-tellus` repo (design §12, ADR-0004): a core library with no user interface, a CLI, and an xUnit test project. Calling a non-deterministic API fails the build, and all randomness goes through the counter-based keyed random source copied from `new-tellus`. Running the CLI with no arguments prints its usage.

**Blocked by:** None (can start immediately)

**Status:** ready-for-agent

- [ ] The solution builds with a pinned .NET 10 SDK, as `new-tellus` does, and the test project runs green.
- [ ] Banned APIs fail the build: `System.Random`, wall-clock time, `Guid.NewGuid`, `Stopwatch`, hash codes that vary between runs, and parallel loops. A probe project that calls one of them demonstrably fails to build, and it's kept out of the solution.
- [ ] The keyed random source is copied from `new-tellus` with its tests, not referenced. The same key and counter always give the same draw.
- [ ] The core library references neither the CLI nor Godot.
- [ ] The CLI prints its usage and exits with 0.
