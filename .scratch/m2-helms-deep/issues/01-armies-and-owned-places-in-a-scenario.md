# 01: Armies and owned places in a scenario

**What to build:** A scenario can field armies and give places an owner and fortifications (spec, "World model additions"). An army has an id, a name, a faction, a strength, a morale from 0 to 100, a place and a march pace. An army with a reach-a-place goal marches along routes at its pace, and the chronicle says when it sets out and arrives. The run exposes its armies and place owners, and the CLI's `run` command closes with one line per army giving its strength, morale and place. A scenario with no armies plays exactly as before.

**Blocked by:** None (can start immediately)

**Status:** ready-for-agent

- [ ] A scenario can declare armies and can give places an owner faction and fortifications, in the scenario rather than the shared map. Loading it exposes both through the run.
- [ ] Bad data fails to load with an error that names the field: an unknown faction, place or owner, a negative strength, morale outside 0–100, a march pace of zero or less, or a duplicate army id.
- [ ] An army with a reach-a-place goal marches along routes, taking each route's travel days times its march pace. The chronicle gets departure and arrival entries from the scenario's templates, known to the army's faction.
- [ ] The `run` command prints one closing line per army with its strength, morale and place (or the route it's on).
- [ ] Milestone 1's golden runs, target shares and speed check pass unchanged.
- [ ] The glossary defines strength, morale, fortifications, owner, garrison and march pace, each with an _Avoid_ list.
