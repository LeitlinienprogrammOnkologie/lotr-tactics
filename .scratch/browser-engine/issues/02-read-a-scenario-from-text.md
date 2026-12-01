# 02: Read a scenario from text

**What to build:** A scenario, and the calendar and map it references, can be read from text as well as from paths, because the browser has no file system ([ADR-0004](../../../docs/adr/0004-deterministic-headless-core.md), amendment of December 2026). JSON is read through a source-generated `JsonSerializerContext`, because trimming for WebAssembly breaks reflection-based `System.Text.Json`.

**Blocked by:** none

**Status:** done

- [x] The core can read a scenario given its file name and a way to get the text of any file by a path relative to it, such as `ScenarioFile.Parse(name, read)`. References in a file (`calendar`, `map`) resolve relative to that file, exactly as `DataFile.Resolve` does now.
- [x] `ScenarioFile.Load(path)`, `MapFile.Load` and `CalendarFile.Load` become thin wrappers over reading from text, so there is only one way of reading data. `File.ReadAllText` is the only file access left in the core, used only by these wrappers.
- [x] Reading from text gives a scenario equal to the one `Load` gives, for both slice scenarios.
- [x] Every existing data test passes unchanged, error messages included: a missing file, an empty file, an unknown property, a missing required property and a polymorphic object without its `"kind"` still name the file and say why.
- [x] Reading uses a source-generated context with the same options as today (camelCase, unmapped members disallowed, nullable annotations and required constructor parameters respected, metadata allowed out of order). The core sets `JsonSerializerIsReflectionEnabledByDefault` to `false`, so any path left using reflection fails the tests.
- [x] The golden runs, the target shares and the speed check are unchanged.

## Comments

**Done (agent):**

- API: `ScenarioFile.Parse(string name, Func<string, string?> read)`, where `read` gives the text of the file at a path, or null if there is no such file. It is asked for `name` first, then for the calendar and the map, each resolved against `name` by `DataFile.Resolve` unchanged, so it is handed full paths (in the browser, rooted at `/`). `MapFile.Parse(name, json)` and `CalendarFile.Parse(name, json)` read one file from its text; `name` is only for messages.
- The three `Load` methods are one line each over `Parse`. `DataFile.ReadFile` (null for a missing file or directory) holds the only `File.ReadAllText` in the core; `DataFile.Found` turns a null into the old "Could not find the {what} file" message, and `DataFile.Parse` keeps the "is empty" and "is not valid" messages word for word. The one difference: a missing file's `ScenarioException` no longer carries the `FileNotFoundException` as its inner exception.
- Source generation: each data file has a private context next to its private records (`ScenarioFile.ScenarioJson`, `MapFile.MapJson`, `CalendarFile.CalendarJson`; the names must differ, as the generator's file names collide otherwise), made with `DataFile.NewOptions()`, which keeps today's five options in one place. `DataFile.Parse` takes a `JsonTypeInfo<T>`, so no caller can reach reflection. The polymorphic records come in through `[JsonDerivedType]` with no further listing, and the missing-`"kind"` message is unchanged. Ticket 03 can add a context of its own the same way (`new XJson(DataFile.NewOptions())`, or options of its own for writing).
- Decision: `JsonSerializerIsReflectionEnabledByDefault=false` is set in the core, but a library's runtime switches do not reach the test host (the tests and the map importer use reflection JSON themselves), so it alone cannot fail the tests. The core also sets `IsTrimmable=true`: the trim analyser makes any reflection-based `JsonSerializer` call a build error (IL2026, checked by trying one). The core was already clean under it.
- Seams under test: `ScenarioFile.Parse` (`Scenarios/ScenarioTextTests`): both slice scenarios read from in-memory texts are equivalent (`Assert.Equivalent`, strict) to `Load` and give the same seed-1 chronicle; a calendar or map the reader lacks is named by its resolved path. Every existing data test, golden run, target share and the speed check pass unchanged; the whole suite passes (1070, 4 skipped for missing map layers).

**Code review (agent):**

- One way to read a referenced file: `DataFile.Text(read, path, what)` gives a file's text or says it could not be found, in place of `DataFile.Found(read(path), path, what)` written out four times. `CalendarFile.Read` and `MapFile.Read` (internal) read a file through a reader; `Load` passes the file system, and `ScenarioFile.Parse` passes its own reader, so it reads the calendar the same way it reads the map. Messages and behaviour are unchanged.
- `ScenarioFile.Resolve(name, reference)` (public) gives the full path `Parse` asks its reader for, so a reader that fills its files in advance, as the browser's does, needn't work it out itself (`ScenarioTextTests`: the reader is asked for exactly those paths).
