# 02: Read a scenario from text

**What to build:** A scenario, and the calendar and map it references, can be read from text as well as from paths, because the browser has no file system ([ADR-0004](../../../docs/adr/0004-deterministic-headless-core.md), amendment of December 2026). JSON is read through a source-generated `JsonSerializerContext`, because trimming for WebAssembly breaks reflection-based `System.Text.Json`.

**Blocked by:** none

**Status:** ready-for-agent

- [ ] The core can read a scenario given its file name and a way to get the text of any file by a path relative to it, such as `ScenarioFile.Parse(name, read)`. References in a file (`calendar`, `map`) resolve relative to that file, exactly as `DataFile.Resolve` does now.
- [ ] `ScenarioFile.Load(path)`, `MapFile.Load` and `CalendarFile.Load` become thin wrappers over reading from text, so there is only one way of reading data. `File.ReadAllText` is the only file access left in the core, used only by these wrappers.
- [ ] Reading from text gives a scenario equal to the one `Load` gives, for both slice scenarios.
- [ ] Every existing data test passes unchanged, error messages included: a missing file, an empty file, an unknown property, a missing required property and a polymorphic object without its `"kind"` still name the file and say why.
- [ ] Reading uses a source-generated context with the same options as today (camelCase, unmapped members disallowed, nullable annotations and required constructor parameters respected, metadata allowed out of order). The core sets `JsonSerializerIsReflectionEnabledByDefault` to `false`, so any path left using reflection fails the tests.
- [ ] The golden runs, the target shares and the speed check are unchanged.
