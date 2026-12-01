# 08: The sides tally and closing faction lines

**What to build:** The CLI reports where the factions stood (spec, "Batch report and CLI").

- `batch` gains a sides tally: for each faction, how many runs ended with it good, neutral and evil, how many runs saw it change side (with the first seed), and how many saw its leader succeeded.
- `run` closes, after the army lines, with one line per faction that has a leader or whose disposition moved: its disposition, side and leader. With `--faction`, only that faction's own line.

**Blocked by:** 01, 03

**Status:** ready-for-agent

- [ ] The batch report prints the sides tally after the existing tallies, in faction order. A scenario where no faction has a leader or moves prints nothing new.
- [ ] `run` prints the closing faction lines, for example "Fangorn: disposition 64, good side, led by Treebeard." A faction with no leader says so. With `--faction`, only that faction's line appears.
- [ ] Milestones 1 and 2's `run` and `batch` output is byte-identical, so their goldens are unchanged.
- [ ] CLI tests through `Program.Run` cover both commands, as `RunCommandTests` and `BatchCommandTests` do.

## Comments
