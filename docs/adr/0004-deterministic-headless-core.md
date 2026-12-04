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

## Amendment (December 2026): the viewer is a web app, and the core also runs in the browser

The viewer is chosen: a React app built with Vite, running locally. Fate acts while a run plays, not only before it starts, so the viewer can't just play back runs the CLI wrote as JSON. The same core runs in the browser instead: compiled to WebAssembly, in a Web Worker, so a long tick never freezes the page. The core stays the one engine, and the CLI and batch tuning keep running it natively.

A run stays a pure function of (scenario, seed, fate inputs, engine version) when Fate acts live. Each input is made on the run's current tick and joins the list of inputs the run started with, and that list replays the run exactly. So saves and replays are still a scenario, a seed and the timestamped inputs.

This takes four changes to the core, none of which gives it a reference to a viewer:

- Fate can make an input on the current tick of a run in progress.
- A scenario and the files it references can be read from text, not only from paths, since the browser has no file system. JSON reading uses source generation, because trimming for WebAssembly breaks reflection.
- A run's state and new chronicle entries can be read as plain records that serialise to JSON.
- Exponentials, logarithms and cosines are computed in the core's own code, not by the runtime's maths library, which may differ in the last bit between native .NET and WebAssembly. Square roots, `decimal` and integer arithmetic already agree everywhere.

### Considered Options

- **Next.js**: rejected. Nothing needs a server, and server rendering gets in the way of loading WebAssembly in a worker. It only pays off for showing runs online, and that would publish map positions derived from ME-GIS, which design §13 keeps local.
- **The core rewritten in TypeScript**: rejected for the reasons above, and more: Fate's points are `decimal`, which JavaScript lacks, and the browser's SHA-256 is asynchronous only. The CLI's batch tuning would need porting too, or two engines kept in step.
- **Blazor WebAssembly, with the user interface in C#**: rejected. It runs the same core, but .NET in the browser is effectively single-threaded, so it would still need a worker. React suits the map and panels better.
- **A local .NET server feeding a page over a socket**: rejected, because the game has to run in the browser alone.
- **Godot 4.7 in C#**: rejected. The viewer is mostly text and panels, and a browser needs nothing installed.

### Consequences

The golden runs have to give the same chronicle in the browser as natively, so the browser build gets a golden-run check of its own. Batch runs stay in the CLI. Rewinding a run means replaying it from tick 0 with the edited inputs, which takes well under a second for the slice scenarios; checkpoints to rewind from wait until the full default scenario shows they're needed.

## Amendment (December 2026): a batch may use several processes

`batch` may share its seeds out over several processes of the CLI. The core stays single-threaded, parallel loops stay banned, and each run stays a pure function of its inputs. The seeds are shared out in a fixed way and the results combined in seed order, so the report is the same to the byte with any number of processes, and a test checks it.

It's an option, not how speed is judged: the whole world's speed check times one process, so a slow core can't hide behind more of them. Threads inside the core were rejected again, since they would put the order of work, and so determinism, at risk in every rule.

## Amendment (December 2026): how far a run is played on is an input

A run that has ended can be played on, day by day, when the person watching asks ([ADR-0003](0003-run-until-one-side-falls.md), amended). How many days it was played on is an input of the run, as Fate's are: the run is a pure function of (scenario, seed, fate inputs, days played on, engine version), and those replay it exactly. So a save of a run that was played on holds that number too. It needs no more than a number, since Fate is closed after the ending and nothing else acts on a run.

The alternative, a run that simply keeps stepping after its ending, was rejected. The CLI, batches and golden runs rely on an ended run staying as it was, and a caller that steps too far by mistake should be told.
