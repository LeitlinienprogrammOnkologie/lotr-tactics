# 08: Reports and the snapshot for many sides

**What to build:** The CLI's closing faction lines, the batch's sides tally and the run snapshot show any number of sides (spec, "Reports and snapshot").

**Blocked by:** 03, 05

**Status:** ready-for-agent

- [ ] `run`'s closing faction line is unchanged for a scenario with two hostile sides ("disposition 64, good side, led by …"). With more sides, it gives the disposition toward each side in declaration order, by the side's name.
- [ ] The batch's sides tally has one column per declared side, headed by its name, then neutral. The counts are unchanged. The CLI tests' expected text is updated for the new headers only.
- [ ] The run snapshot gains:
  - the scenario's sides, with ids and names
  - the hostile pairs as they stand now
  - each faction's dispositions toward each side
- [ ] Snapshots still serialise to JSON and back through the source-generated context with nothing lost. The tick-1 snapshot golden is regenerated for the new fields only.
- [ ] The browser engine's exports carry the new snapshot fields, and `npm run golden` passes.
- [ ] CLI tests through `Program.Run` cover a three-side scenario's closing lines and tally.
